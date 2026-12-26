using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpManagementTests
{
    [Theory]
    [InlineData("owner", HttpStatusCode.OK, HttpStatusCode.NoContent)]
    [InlineData("admin", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("member", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("outsider", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized)]
    [InlineData("missing-csrf", HttpStatusCode.OK, HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.OK, HttpStatusCode.BadRequest)]
    public async Task Management_EnforcesAuthorizationAndCsrf(
        string scenario,
        HttpStatusCode expectedList,
        HttpStatusCode expectedRevoke)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-management-owner");

        var actor = await fixture.CreateUserAsync(
            "http-management-actor");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        if (scenario is "admin" or "member")
        {
            await AddMemberAsync(
                fixture,
                workspace.Id,
                actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);
        }

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            "management-recipient@example.com");

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        string? csrf = null;

        if (scenario != "anonymous")
        {
            csrf = await LoginAsync(
                fixture,
                scenario is "admin" or "member" or "outsider"
                    ? actor.Email!
                    : owner.Email!);
        }

        using var list = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/invitations");

        Assert.Equal(expectedList, list.StatusCode);

        if (expectedList == HttpStatusCode.OK)
        {
            Assert.True(list.Headers.CacheControl?.NoStore);

            var body = await list.Content.ReadAsStringAsync();

            Assert.DoesNotContain(token, body);
            Assert.DoesNotContain(invitation.TokenHash, body);
            Assert.DoesNotContain(delivery.ProtectedToken!, body);

            using var document = JsonDocument.Parse(body);

            var item = Assert.Single(
                document.RootElement.EnumerateArray());

            var properties = item.EnumerateObject()
                .Select(property => property.Name)
                .OrderBy(name => name)
                .ToArray();

            Assert.Equal(
                new[]
                {
                    "createdAt", "deliveredAt", "deliveryStatus", "expiresAt",
                    "id",
                    "recipientEmail",
                    "status"
                },
                properties);
        }

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var revoke = await RevokeAsync(
            fixture, workspace.Id, invitation.Id, csrf);

        Assert.Equal(expectedRevoke, revoke.StatusCode);

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        var revoked = expectedRevoke == HttpStatusCode.NoContent;

        Assert.Equal(revoked, stored.RevokedAt.HasValue);

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            revoked
                ? WorkspaceInvitationDeliveryStatus.Cancelled
                : WorkspaceInvitationDeliveryStatus.Pending,
            storedDelivery.Status);

        if (revoked)
        {
            Assert.Null(storedDelivery.ProtectedToken);

            using var repeated = await RevokeAsync(
                fixture, workspace.Id, invitation.Id, csrf);

            Assert.Equal(HttpStatusCode.NotFound,
                repeated.StatusCode);
        }
        else
        {
            Assert.Equal(delivery.ProtectedToken,
                storedDelivery.ProtectedToken);
        }
    }
}

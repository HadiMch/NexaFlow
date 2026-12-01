using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpPreviewTests
{
    [Theory]
    [InlineData("valid", HttpStatusCode.OK)]
    [InlineData("existing-member", HttpStatusCode.OK)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("wrong-account", HttpStatusCode.BadRequest)]
    [InlineData("wrong-token", HttpStatusCode.BadRequest)]
    [InlineData("expired", HttpStatusCode.BadRequest)]
    [InlineData("revoked", HttpStatusCode.BadRequest)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    public async Task Preview_ValidatesWithoutConsumingInvitation(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("preview-owner");

        var recipient = await fixture.CreateUserAsync(
            "preview-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        if (scenario == "existing-member")
        {
            await AddMemberAsync(
                fixture, workspace.Id, recipient.Id,
                WorkspaceRole.Member);
        }

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        if (scenario == "expired")
        {
            invitation.ExpiresAt = helper.Clock.Now.AddSeconds(-1);
        }

        if (scenario == "revoked")
        {
            invitation.RevokedAt = helper.Clock.Now;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        string? csrf = null;

        if (scenario != "anonymous")
        {
            csrf = await LoginAsync(
                fixture,
                scenario == "wrong-account"
                    ? owner.Email!
                    : recipient.Email!);
        }

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/workspace-invitations/{invitation.Id}/preview");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        request.Content = JsonContent.Create(new
        {
            Token = scenario == "wrong-token"
                ? helper.Security.Tokens.GenerateToken()
                : token
        });

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);

        if (expected == HttpStatusCode.OK)
        {
            Assert.True(response.Headers.CacheControl?.NoStore);

            var body = await response.Content.ReadAsStringAsync();

            Assert.DoesNotContain(token, body);
            Assert.DoesNotContain(invitation.TokenHash, body);
            Assert.DoesNotContain(delivery.ProtectedToken!, body);

            var preview = await response.Content
                .ReadFromJsonAsync<WorkspaceInvitationPreviewDto>();

            Assert.NotNull(preview);
            Assert.Equal(invitation.Id, preview.InvitationId);
            Assert.Equal(workspace.Name, preview.WorkspaceName);
            Assert.Equal(invitation.ExpiresAt, preview.ExpiresAt);

            Assert.Equal(
                scenario == "existing-member",
                preview.AlreadyMember);
        }

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);

        Assert.Equal(
            scenario == "existing-member" ? 2 : 1,
            await fixture.Db.WorkspaceMemberships
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id));
    }
}

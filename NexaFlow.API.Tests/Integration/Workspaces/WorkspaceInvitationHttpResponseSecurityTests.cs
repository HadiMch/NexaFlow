using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpResponseSecurityTests
{
    [Theory]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("wrong-account", HttpStatusCode.BadRequest)]
    [InlineData("wrong-token", HttpStatusCode.BadRequest)]
    [InlineData("malformed-token", HttpStatusCode.BadRequest)]
    [InlineData("expired", HttpStatusCode.BadRequest)]
    [InlineData("revoked", HttpStatusCode.BadRequest)]
    [InlineData("missing-decision", HttpStatusCode.BadRequest)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    public async Task InvalidResponse_DoesNotGrantMembership(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-rejection-owner");

        var recipient = await fixture.CreateUserAsync(
            "http-rejection-recipient");

        var outsider = await fixture.CreateUserAsync(
            "http-rejection-outsider");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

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
                    ? outsider.Email!
                    : recipient.Email!);
        }

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        var suppliedToken = scenario switch
        {
            "wrong-token" => helper.Security.Tokens.GenerateToken(),
            "malformed-token" => "invalid-token",
            _ => token
        };

        using var response = await RespondAsync(
            fixture,
            invitation.Id,
            suppliedToken,
            scenario == "missing-decision" ? null : true,
            csrf);

        Assert.Equal(expected, response.StatusCode);

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.AcceptedByUserId);

        Assert.Equal(
            invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId != owner.Id));

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);
    }
}

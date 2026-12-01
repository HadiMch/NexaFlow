using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationRevocationAuthorizationTests
{
    [Theory]
    [InlineData("member")]
    [InlineData("admin")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    [InlineData("other-workspace")]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("revoked")]
    public async Task UnauthorizedOrTerminalInvitation_IsNotModified(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "revoke-security-owner",
            isActive: scenario != "inactive-owner");

        var recipient = await fixture.CreateUserAsync(
            "revoke-security-recipient");

        var actor = await fixture.CreateUserAsync(
            "revoke-security-actor");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var actorId = owner.Id;
        var workspaceId = workspace.Id;

        if (scenario is "member" or "admin")
        {
            await WorkspaceMemberRoleTestHelper.AddMemberAsync(
                fixture,
                workspace.Id,
                actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);

            actorId = actor.Id;
        }

        if (scenario == "outsider")
        {
            actorId = actor.Id;
        }

        if (scenario == "other-workspace")
        {
            var other = await fixture.CreateWorkspaceAsync(actor);

            await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
                fixture, other.Id, actor.Id);

            workspaceId = other.Id;
            actorId = actor.Id;
        }

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, _) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        switch (scenario)
        {
            case "accepted":
                invitation.AcceptedAt = helper.Clock.Now;
                invitation.AcceptedByUserId = recipient.Id;
                break;

            case "declined":
                invitation.DeclinedAt = helper.Clock.Now;
                break;

            case "revoked":
                invitation.RevokedAt = helper.Clock.Now;
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationRevocationService(
            fixture.Db,
            new WorkspaceInvitationOwnerLockService(fixture.Db),
            new WorkspaceInvitationDeliveryCancellationService(
                fixture.Db),
            helper.Clock.Clock);

        var expected = scenario is
            "member" or "admin" or "outsider" or "inactive-owner"
                ? WorkspaceInvitationRevocationResult.Forbidden
                : WorkspaceInvitationRevocationResult.Unavailable;

        Assert.Equal(expected, await service.RevokeAsync(
            workspaceId, invitation.Id, actorId));

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);
        Assert.Equal(invitation.AcceptedAt, stored.AcceptedAt);
        Assert.Equal(invitation.DeclinedAt, stored.DeclinedAt);
        Assert.Equal(invitation.RevokedAt, stored.RevokedAt);

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);
        Assert.Equal(delivery.ConcurrencyStamp,
            storedDelivery.ConcurrencyStamp);
    }
}

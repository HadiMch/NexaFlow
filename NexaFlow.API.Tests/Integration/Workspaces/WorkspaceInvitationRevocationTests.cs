using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationRevocationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OwnerRevocation_InvalidatesInvitationAndDelivery(
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("revoke-owner");

        var recipient = await fixture.CreateUserAsync(
            "revoke-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        if (processing)
        {
            MarkProcessing(delivery);
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationRevocationService(
            fixture.Db,
            new WorkspaceInvitationOwnerLockService(fixture.Db),
            new WorkspaceInvitationDeliveryCancellationService(
                fixture.Db),
            helper.Clock.Clock);

        Assert.Equal(
            WorkspaceInvitationRevocationResult.Revoked,
            await service.RevokeAsync(
                workspace.Id, invitation.Id, owner.Id));

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(helper.Clock.Now, stored.RevokedAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.NotEqual(
            invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            storedDelivery.Status);

        Assert.Null(storedDelivery.ProtectedToken);
        Assert.Null(storedDelivery.LeaseId);
        Assert.Null(storedDelivery.LeaseExpiresAt);

        Assert.Equal(
            WorkspaceInvitationRevocationResult.Unavailable,
            await service.RevokeAsync(
                workspace.Id, invitation.Id, owner.Id));

        Assert.Equal(
            WorkspaceInvitationResponseResult.InvalidInvitation,
            await helper.CreateService(fixture.Db).RespondAsync(
                invitation.Id, recipient.Id, token, true));

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id));
    }
}

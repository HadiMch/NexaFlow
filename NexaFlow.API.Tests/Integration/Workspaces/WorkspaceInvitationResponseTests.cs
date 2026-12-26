using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationResponseTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task Response_AtomicallyConsumesInvitation(
        bool accept,
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("response-owner");

        var recipient = await fixture.CreateUserAsync(
            "response-recipient");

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

        var service = helper.CreateService(fixture.Db);

        Assert.Equal(
            accept
                ? WorkspaceInvitationResponseResult.Accepted
                : WorkspaceInvitationResponseResult.Declined,
            await service.RespondAsync(
                invitation.Id, recipient.Id, token, accept));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(
            accept ? (DateTime?)helper.Clock.Now : null,
            stored.AcceptedAt);

        Assert.Equal(
            accept ? null : (DateTime?)helper.Clock.Now,
            stored.DeclinedAt);

        Assert.Equal(
            accept ? recipient.Id : null,
            stored.AcceptedByUserId);

        Assert.Null(stored.RevokedAt);

        Assert.NotEqual(
            invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var membership = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id);

        if (accept)
        {
            Assert.NotNull(membership);
            Assert.Equal(WorkspaceRole.Member, membership.Role);
        }
        else
        {
            Assert.Null(membership);
        }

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
            WorkspaceInvitationResponseResult.InvalidInvitation,
            await service.RespondAsync(
                invitation.Id, recipient.Id, token, accept));

        Assert.Equal(
            WorkspaceInvitationResponseResult.InvalidInvitation,
            await service.RespondAsync(
                invitation.Id, recipient.Id, token, !accept));

        Assert.Equal(
            accept ? 2 : 1,
            await fixture.Db.WorkspaceMemberships
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id));
    }
}

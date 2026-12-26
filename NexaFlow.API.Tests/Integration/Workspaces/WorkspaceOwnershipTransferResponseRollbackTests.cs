using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseRollbackTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CommitFailure_RestoresOriginalState(bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, _) = helper.AddInvitation(
            fixture.Db, workspace.Id, owner.Id,
            "rollback@example.com");

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var interceptor =
            new WorkspaceOwnershipTransferCommitFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateResponseService(db).RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id, accept));

        Assert.True(interceptor.Triggered);
        Assert.Empty(db.ChangeTracker.Entries());

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(owner.Id,
            Assert.Single(memberships,
                member => member.Role == WorkspaceRole.Owner).UserId);

        Assert.Equal(WorkspaceRole.Member,
            memberships.Single(member =>
                member.UserId == recipient.Id).Role);

        var storedInvitation = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Null(storedInvitation.RevokedAt);
        Assert.Equal(invitation.ConcurrencyStamp,
            storedInvitation.ConcurrencyStamp);

        var storedDelivery = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);
    }
}

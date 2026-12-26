using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferMembershipRollbackTests
{
    [Fact]
    public async Task CommitFailure_RestoresMembershipAndTransfer()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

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
            () => new WorkspaceMembershipService(db, TimeProvider.System)
                .RemoveMemberAsync(
                    workspace.Id,
                    owner.Id,
                    recipient.Id,
                    default));

        Assert.True(interceptor.Triggered);

        Assert.True(await fixture.Db.WorkspaceMemberships
            .AnyAsync(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == recipient.Id));

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == issuance.TransferId);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
    }
}

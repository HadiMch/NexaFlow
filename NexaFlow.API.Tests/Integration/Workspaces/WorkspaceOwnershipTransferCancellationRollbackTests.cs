using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationRollbackTests
{
    [Fact]
    public async Task CommitFailure_PreservesPendingTransfer()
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

        var id = issuance.TransferId!.Value;

        var original = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        var interceptor =
            new WorkspaceOwnershipTransferCommitFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateCancellationService(db).CancelAsync(
                workspace.Id, id, owner.Id));

        Assert.True(interceptor.Triggered);
        Assert.Empty(db.ChangeTracker.Entries());

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.Equal(original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var retry = await CreateCancellationService(fixture.Db)
            .CancelAsync(workspace.Id, id, owner.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Cancelled,
            retry);
    }
}

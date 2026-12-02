using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceCancellationTests
{
    [Fact]
    public async Task CancellationAfterSave_PreventsCommit()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        using var cancellation = new CancellationTokenSource();

        var interceptor =
            new WorkspaceOwnershipTransferCancellationInterceptor(
                cancellation);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(db).IssueAsync(
                workspace.Id,
                owner.Id,
                recipient.Id,
                cancellation.Token));

        Assert.True(interceptor.Triggered);
        Assert.True(cancellation.IsCancellationRequested);
        Assert.Empty(db.ChangeTracker.Entries());

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        var retry = await CreateService(fixture.Db).IssueAsync(
            workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            retry.Status);
    }
}

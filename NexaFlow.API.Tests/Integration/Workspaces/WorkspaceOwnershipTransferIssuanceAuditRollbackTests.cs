using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceAuditRollbackTests
{
    [Fact]
    public async Task FailedCommit_RollsBackTransferAndAudit()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var interceptor =
            new WorkspaceOwnershipTransferCommitFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(db).IssueAsync(
                workspace.Id, owner.Id, recipient.Id));

        Assert.True(interceptor.Triggered);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}

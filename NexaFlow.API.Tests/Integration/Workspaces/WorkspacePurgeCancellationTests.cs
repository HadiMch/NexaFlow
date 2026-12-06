using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeCancellationTests
{
    [Fact]
    public async Task CancelledPurge_PreservesWorkspaceAndAudit()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-cancel");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.PurgeAsync(
                workspace.Id,
                "admin",
                "Approved permanent removal",
                cancellation.Token));

        Assert.True(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));

        Assert.Empty(await fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync());
    }
}
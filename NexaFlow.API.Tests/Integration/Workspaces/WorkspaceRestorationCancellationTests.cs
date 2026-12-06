using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using NexaFlow.API.Models;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceRestorationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationCancellationTests
{
    [Fact]
    public async Task CancelledRestoration_DoesNotChangeWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-cancel");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await MarkPendingAsync(fixture, workspace.Id, owner.Id);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var service = new WorkspaceRestorationService(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.RestoreAsync(
                workspace.Id,
                owner.Id,
                cancellation.Token));

        Assert.Null(fixture.Db.Database.CurrentTransaction);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);

        Assert.NotNull(stored.PurgeEligibleAt);
        Assert.Equal(owner.Id, stored.DeletionRequestedByUserId);
    }
}

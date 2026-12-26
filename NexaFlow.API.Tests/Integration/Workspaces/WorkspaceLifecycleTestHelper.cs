using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceLifecycleTestHelper
{
    internal static async Task SetRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId,
        WorkspaceRole role)
    {
        var updated = await fixture.Db.WorkspaceMemberships
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                item.UserId == userId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(item => item.Role, role));

        Assert.Equal(1, updated);
        fixture.Db.ChangeTracker.Clear();
    }

    internal static async Task MarkPendingAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string requesterId)
    {
        var now = DateTime.UtcNow;

        var updated = await fixture.Db.Workspaces
            .Where(item =>
                item.Id == workspaceId &&
                item.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.LifecycleStatus,
                    WorkspaceLifecycleStatus.PendingDeletion)
                .SetProperty(
                    item => item.DeletionRequestedAt,
                    (DateTime?)now)
                .SetProperty(
                    item => item.PurgeEligibleAt,
                    (DateTime?)now.AddDays(30))
                .SetProperty(
                    item => item.DeletionRequestedByUserId,
                    requesterId));

        Assert.Equal(1, updated);
        fixture.Db.ChangeTracker.Clear();
    }
}

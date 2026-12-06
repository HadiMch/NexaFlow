using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspacePurgeTestHelper
{
    internal static async Task MarkPurgeEligibleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string ownerId)
    {
        var membershipUpdated =
            await fixture.Db.WorkspaceMemberships
                .Where(item =>
                    item.WorkspaceId == workspaceId &&
                    item.UserId == ownerId)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        item => item.Role,
                        WorkspaceRole.Owner));

        Assert.Equal(1, membershipUpdated);

        var now = DateTime.UtcNow;

        var workspaceUpdated =
            await fixture.Db.Workspaces
                .Where(item => item.Id == workspaceId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.LifecycleStatus,
                        WorkspaceLifecycleStatus.PendingDeletion)
                    .SetProperty(
                        item => item.DeletionRequestedAt,
                        (DateTime?)now.AddDays(-31))
                    .SetProperty(
                        item => item.PurgeEligibleAt,
                        (DateTime?)now.AddDays(-1))
                    .SetProperty(
                        item => item.DeletionRequestedByUserId,
                        ownerId));

        Assert.Equal(1, workspaceUpdated);
        fixture.Db.ChangeTracker.Clear();
    }
}
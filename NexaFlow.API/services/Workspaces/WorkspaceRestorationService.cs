using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceRestorationResult(
    Guid WorkspaceId,
    DateTime RestoredAt);

public sealed class WorkspaceRestorationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceRestorationResult?> RestoreAsync(
        Guid workspaceId,
        string userId,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Workspace restoration requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                ct);

        try
        {
            var lifecycle =
                new WorkspaceLifecycleLockService(db);

            if (!await lifecycle.AcquirePendingAsync(
                    workspaceId, ct))
            {
                return null;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var updated = await db.Workspaces
                .Where(workspace =>
                    workspace.Id == workspaceId &&
                    workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.PendingDeletion &&
                    workspace.PurgeEligibleAt > now)
                .Where(workspace =>
                    db.WorkspaceMemberships.Any(membership =>
                        membership.WorkspaceId == workspace.Id &&
                        membership.UserId == userId &&
                        membership.Role == WorkspaceRole.Owner &&
                        membership.User.IsActive))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        workspace => workspace.LifecycleStatus,
                        WorkspaceLifecycleStatus.Active)
                    .SetProperty(
                        workspace => workspace.DeletionRequestedAt,
                        (DateTime?)null)
                    .SetProperty(
                        workspace => workspace.PurgeEligibleAt,
                        (DateTime?)null)
                    .SetProperty(
                        workspace => workspace.DeletionRequestedByUserId,
                        (string?)null),
                    ct);

            if (updated != 1)
            {
                return null;
            }

            await transaction.CommitAsync(CancellationToken.None);

            return new WorkspaceRestorationResult(
                workspaceId,
                now);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}

using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceDeletionRequestResult(
    Guid WorkspaceId,
    DateTime DeletionRequestedAt,
    DateTime PurgeEligibleAt);

public sealed class WorkspaceDeletionRequestService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan RecoveryPeriod =
        TimeSpan.FromDays(30);

    public async Task<WorkspaceDeletionRequestResult?> RequestAsync(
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
                "Workspace deletion requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                ct);

        try
        {
            var lifecycle = new WorkspaceLifecycleLockService(db);

            if (!await lifecycle.AcquireActiveAsync(workspaceId, ct))
            {
                return null;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var purgeEligibleAt = now.Add(RecoveryPeriod);

            var updated = await db.Workspaces
                .Where(workspace =>
                    workspace.Id == workspaceId &&
                    workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active)
                .Where(workspace =>
                    db.WorkspaceMemberships.Any(membership =>
                        membership.WorkspaceId == workspace.Id &&
                        membership.UserId == userId &&
                        membership.Role == WorkspaceRole.Owner &&
                        membership.User.IsActive))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        workspace => workspace.LifecycleStatus,
                        WorkspaceLifecycleStatus.PendingDeletion)
                    .SetProperty(
                        workspace => workspace.DeletionRequestedAt,
                        (DateTime?)now)
                    .SetProperty(
                        workspace => workspace.PurgeEligibleAt,
                        (DateTime?)purgeEligibleAt)
                    .SetProperty(
                        workspace => workspace.DeletionRequestedByUserId,
                        userId),
                    ct);

            if (updated != 1)
            {
                return null;
            }

            await transaction.CommitAsync(CancellationToken.None);

            return new WorkspaceDeletionRequestResult(
                workspaceId,
                now,
                purgeEligibleAt);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}

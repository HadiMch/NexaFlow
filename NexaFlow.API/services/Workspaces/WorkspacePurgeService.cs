using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspacePurgeResult(
    Guid WorkspaceId,
    string WorkspaceName,
    DateTime PurgedAt);

public sealed class WorkspacePurgeService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<WorkspacePurgeResult?> PurgeAsync(
        Guid workspaceId,
        string administratorId,
        string reason,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(administratorId) ||
            string.IsNullOrWhiteSpace(reason) ||
            reason.Trim().Length > 500)
        {
            return null;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Workspace purge requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var workspace = await db.Workspaces
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Workspaces"
                    WHERE "Id" = {workspaceId}
                    FOR UPDATE
                    """)
                .SingleOrDefaultAsync(ct);

            if (workspace is null ||
                workspace.LifecycleStatus !=
                    WorkspaceLifecycleStatus.PendingDeletion)
            {
                return null;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (workspace.PurgeEligibleAt is null ||
                workspace.PurgeEligibleAt.Value > now ||
                workspace.DeletionRequestedAt is null ||
                string.IsNullOrWhiteSpace(
                    workspace.DeletionRequestedByUserId))
            {
                return null;
            }

            var audit = new WorkspacePurgeAuditEvent
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                WorkspaceName = workspace.Name,
                PurgedByUserId = administratorId,
                DeletionRequestedByUserId =
                    workspace.DeletionRequestedByUserId,
                Reason = reason.Trim(),
                DeletionRequestedAt =
                    workspace.DeletionRequestedAt.Value,
                PurgeEligibleAt =
                    workspace.PurgeEligibleAt.Value,
                PurgedAt = now
            };

            db.WorkspacePurgeAuditEvents.Add(audit);

            await db.SaveChangesAsync(ct);

            await db.BusinessTasks
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            await db.Products
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            await db.Customers
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            await db.WorkspaceInvitations
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            await db.WorkspaceOwnershipTransfers
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            await db.WorkspaceMemberships
                .Where(item => item.WorkspaceId == workspaceId)
                .ExecuteDeleteAsync(ct);

            var deleted = await db.Workspaces
                .Where(item => item.Id == workspaceId &&
                    item.LifecycleStatus ==
                        WorkspaceLifecycleStatus.PendingDeletion)
                .ExecuteDeleteAsync(ct);

            if (deleted != 1)
            {
                throw new InvalidOperationException(
                    "Workspace purge could not complete.");
            }

            await transaction.CommitAsync(CancellationToken.None);

            return new WorkspacePurgeResult(
                workspaceId,
                workspace.Name,
                now);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
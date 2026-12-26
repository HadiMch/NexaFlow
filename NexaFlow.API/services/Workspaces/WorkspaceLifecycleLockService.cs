using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceLifecycleLockService(AppDbContext db)
{
    public Task<bool> AcquireActiveAsync(
        Guid workspaceId,
        CancellationToken ct = default)
        => AcquireAsync(
            workspaceId,
            WorkspaceLifecycleStatus.Active,
            ct);

    public Task<bool> AcquirePendingAsync(
        Guid workspaceId,
        CancellationToken ct = default)
        => AcquireAsync(
            workspaceId,
            WorkspaceLifecycleStatus.PendingDeletion,
            ct);

    private async Task<bool> AcquireAsync(
        Guid workspaceId,
        WorkspaceLifecycleStatus expectedStatus,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Workspace lifecycle locking requires a transaction.");
        }

        if (workspaceId == Guid.Empty)
        {
            return false;
        }

        var workspaces = await db.Workspaces
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "Workspaces"
                WHERE "Id" = {workspaceId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        return workspaces.Count == 1 &&
            workspaces[0].LifecycleStatus == expectedStatus;
    }
}

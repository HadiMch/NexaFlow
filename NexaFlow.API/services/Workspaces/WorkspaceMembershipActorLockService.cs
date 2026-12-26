using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceMembershipActorLockService(
    AppDbContext db)
{
    public async Task<bool> AcquireAsync(
        Guid workspaceId,
        string actorUserId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Owner authorization locking requires a transaction.");
        }

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {actorUserId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        var account = accounts.SingleOrDefault();

        if (account is null || !account.IsActive)
        {
            return false;
        }

        var lifecycle = new WorkspaceLifecycleLockService(db);

        if (!await lifecycle.AcquireActiveAsync(workspaceId, ct))
        {
            return false;
        }


        var memberships = await db.WorkspaceMemberships
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "WorkspaceMemberships"
                WHERE "WorkspaceId" = {workspaceId}
                  AND "UserId" = {actorUserId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        return memberships.SingleOrDefault()?.Role is WorkspaceRole.Owner or WorkspaceRole.Admin or WorkspaceRole.Member;
    }
}

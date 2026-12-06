using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationResponseLockService(
    AppDbContext db)
{
    public async Task<bool> AcquireAsync(
        Guid invitationId,
        Guid workspaceId,
        string inviterId,
        string recipientId,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Invitation response locking requires a transaction.");
        }

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {inviterId}
                   OR "Id" = {recipientId}
                ORDER BY "Id"
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (accounts.Count != 2)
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
                  AND "UserId" = {inviterId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (memberships.Count != 1)
        {
            return false;
        }

        var invitations = await db.WorkspaceInvitations
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "WorkspaceInvitations"
                WHERE "Id" = {invitationId}
                  AND "WorkspaceId" = {workspaceId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        return invitations.Count == 1;
    }
}

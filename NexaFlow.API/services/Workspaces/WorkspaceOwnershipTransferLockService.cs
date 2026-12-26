using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferLockService(
    AppDbContext db)
{
    public async Task<bool> AcquireAsync(
        Guid workspaceId,
        string ownerId,
        string recipientId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Ownership transfer locking requires a transaction.");
        }

        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, ownerId, recipientId))
        {
            return false;
        }

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {ownerId}
                   OR "Id" = {recipientId}
                ORDER BY "Id"
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (accounts.Count != 2 ||
            accounts.Any(account => !account.IsActive))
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

        if (workspaces.Count != 1 ||
            workspaces[0].LifecycleStatus !=
                WorkspaceLifecycleStatus.Active)
        {
            return false;
        }

        var memberships = await db.WorkspaceMemberships
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "WorkspaceMemberships"
                WHERE "WorkspaceId" = {workspaceId}
                  AND (
                    "UserId" = {ownerId}
                    OR "UserId" = {recipientId}
                    OR "Role" = 'Owner'
                  )
                ORDER BY "UserId"
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        return memberships.Any(member =>
                   member.UserId == ownerId) &&
               memberships.Any(member =>
                   member.UserId == recipientId);
    }
}

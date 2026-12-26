using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationAuthorizationLockService(
    AppDbContext db)
{
    public async Task<bool> AcquireAsync(
        AiConversationScope scope,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Conversation authorization requires a transaction.");
        }

        if (string.IsNullOrWhiteSpace(scope.UserId) ||
            scope.WorkspaceId == Guid.Empty)
        {
            return false;
        }

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {scope.UserId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (accounts.SingleOrDefault()?.IsActive != true)
        {
            return false;
        }

        var lifecycle = new WorkspaceLifecycleLockService(db);

        if (!await lifecycle.AcquireActiveAsync(
                scope.WorkspaceId, ct))
        {
            return false;
        }

        var memberships = await db.WorkspaceMemberships
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "WorkspaceMemberships"
                WHERE "WorkspaceId" = {scope.WorkspaceId}
                  AND "UserId" = {scope.UserId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        return memberships.SingleOrDefault()?.Role is
            WorkspaceRole.Member or
            WorkspaceRole.Admin or
            WorkspaceRole.Owner;
    }
}

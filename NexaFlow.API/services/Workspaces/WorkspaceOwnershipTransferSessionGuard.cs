using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferSessionGuard(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> AcquireAsync(
        Guid sessionId,
        string? userId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Session locking requires a transaction.");
        }

        if (sessionId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation.IsValidUserId(userId))
        {
            return false;
        }

        var sessions = await db.AccountSessions
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AccountSessions"
                WHERE "Id" = {sessionId}
                  AND "UserId" = {userId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (sessions.Count != 1)
        {
            return false;
        }

        var session = sessions[0];
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return session.RevokedAt is null &&
            session.CreatedAt <= now &&
            session.ExpiresAt > now;
    }
}

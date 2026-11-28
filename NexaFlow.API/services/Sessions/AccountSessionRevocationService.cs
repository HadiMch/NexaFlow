using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionRevocationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> RevokeAsync(
        string userId,
        Guid sessionId,
        string reason,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ValidateReason(reason);

        if (sessionId == Guid.Empty)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var affected = await db.AccountSessions
            .Where(session =>
                session.Id == sessionId &&
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        session => session.RevokedAt,
                        (DateTime?)now)
                    .SetProperty(
                        session => session.RevocationReason,
                        reason),
                ct);

        return affected == 1;
    }

    public async Task<int> RevokeAllAsync(
        string userId,
        string reason,
        Guid? exceptSessionId = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ValidateReason(reason);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var query = db.AccountSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now);

        if (exceptSessionId.HasValue)
        {
            query = query.Where(session =>
                session.Id != exceptSessionId.Value);
        }

        return await query.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(
                    session => session.RevokedAt,
                    (DateTime?)now)
                .SetProperty(
                    session => session.RevocationReason,
                    reason),
            ct);
    }

    private static void ValidateReason(string reason)
    {
        if (reason is not (
            AccountSessionRevocationReasons.Logout or
            AccountSessionRevocationReasons.UserRequested or
            AccountSessionRevocationReasons.RevokeOthers or
            AccountSessionRevocationReasons.SecurityChange))
        {
            throw new ArgumentException(
                "Invalid session revocation reason.",
                nameof(reason));
        }
    }
}

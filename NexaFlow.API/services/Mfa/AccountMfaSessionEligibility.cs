using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaSessionEligibility(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> IsEligibleAsync(
        ApplicationUser account,
        Guid sessionId,
        string expectedSecurityStamp,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "MFA session validation requires a transaction.");

        if (!account.IsActive ||
            !account.EmailConfirmed ||
            sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(expectedSecurityStamp) ||
            !string.Equals(
                account.SecurityStamp,
                expectedSecurityStamp,
                StringComparison.Ordinal))
        {
            return false;
        }

        var sessions = await db.AccountSessions
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AccountSessions"
                WHERE "Id" = {sessionId}
                AND "UserId" = {account.Id}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        var session = sessions.SingleOrDefault();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return session is not null &&
            session.RevokedAt is null &&
            session.CreatedAt <= now &&
            session.ExpiresAt > now;
    }
}

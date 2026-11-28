using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionActivityService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan UpdateInterval =
        TimeSpan.FromMinutes(5);

    public async Task RecordAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default)
    {
        if (sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var cutoff = now.Subtract(UpdateInterval);

        await db.AccountSessions
            .Where(session =>
                session.Id == sessionId &&
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now &&
                session.LastSeenAt <= cutoff)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    session => session.LastSeenAt,
                    now),
                ct);
    }
}

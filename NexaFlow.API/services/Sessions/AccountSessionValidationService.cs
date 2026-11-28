using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionValidationService(
    AppDbContext db,
    TimeProvider timeProvider,
    AccountSessionActivityService activity)
{
    public async Task<bool> IsValidAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default)
    {
        if (sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var lastSeenAt = await db.AccountSessions
            .AsNoTracking()
            .Where(session =>
                session.Id == sessionId &&
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now)
            .Select(session => (DateTime?)session.LastSeenAt)
            .SingleOrDefaultAsync(ct);

        if (!lastSeenAt.HasValue)
        {
            return false;
        }

        if (lastSeenAt.Value <=
            now.Subtract(AccountSessionActivityService.UpdateInterval))
        {

            await activity.RecordAsync(
                sessionId,
                userId,
                ct);
        }

        return true;
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiStreamingSessionAuthorizationService(
    AppDbContext db,
    TimeProvider clock)
{
    public Task<bool> IsAuthorizedAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default)
    {
        if (sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return Task.FromResult(false);
        }

        var now = clock.GetUtcNow().UtcDateTime;

        return db.AccountSessions
            .AsNoTracking()
            .AnyAsync(
                session =>
                    session.Id == sessionId &&
                    session.UserId == userId &&
                    session.RevokedAt == null &&
                    session.CreatedAt <= now &&
                    session.ExpiresAt > now,
                ct);
    }
}

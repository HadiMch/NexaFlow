using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionStaleCookieService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyCollection<Guid>> FindStaleAsync(
        IReadOnlyCollection<Guid> sessionIds,
        CancellationToken ct = default)
    {
        if (sessionIds.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var candidates = sessionIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (candidates.Length == 0)
        {
            return Array.Empty<Guid>();
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeIds = await db.AccountSessions
            .AsNoTracking()
            .Where(session =>
                candidates.Contains(session.Id) &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now)
            .Select(session => session.Id)
            .ToListAsync(ct);

        return candidates
            .Except(activeIds)
            .ToArray();
    }
}

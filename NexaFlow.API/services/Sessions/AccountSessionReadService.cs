using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Sessions;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionReadService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<List<AccountSessionResponseDto>> ListAsync(
        string userId,
        Guid currentSessionId,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await db.AccountSessions
            .AsNoTracking()
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now)
            .OrderByDescending(session =>
                session.Id == currentSessionId)
            .ThenByDescending(session => session.CreatedAt)
            .ThenBy(session => session.Id)
            .Select(session => new AccountSessionResponseDto(
                session.Id,
                session.CreatedAt,
                session.ExpiresAt,
                session.LastSeenAt,
                session.UserAgent,
                session.Id == currentSessionId))
            .ToListAsync(ct);
    }
}

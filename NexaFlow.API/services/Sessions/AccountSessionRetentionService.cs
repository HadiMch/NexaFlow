using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionRetentionService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan RetentionPeriod =
        TimeSpan.FromDays(30);

    public async Task<int> DeleteObsoleteAsync(
        CancellationToken ct = default)
    {
        var cutoff = timeProvider.GetUtcNow()
            .UtcDateTime
            .Subtract(RetentionPeriod);

        return await db.AccountSessions
            .Where(session =>
                (session.RevokedAt != null &&
                 session.RevokedAt <= cutoff) ||
                (session.RevokedAt == null &&
                 session.ExpiresAt <= cutoff))
            .ExecuteDeleteAsync(ct);
    }
}

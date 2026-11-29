using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountSecurityEventRetentionService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan RetentionPeriod =
        TimeSpan.FromDays(90);

    public const int BatchSize = 500;

    public async Task<int> DeleteObsoleteAsync(
        CancellationToken ct = default)
    {
        var cutoff = timeProvider.GetUtcNow()
            .UtcDateTime.Subtract(RetentionPeriod);

        var candidates = db.AccountSecurityEvents
            .Where(item => item.OccurredAt <= cutoff)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.Id)
            .Take(BatchSize)
            .Select(item => item.Id);

        return await db.AccountSecurityEvents
            .Where(item =>
                item.OccurredAt <= cutoff &&
                candidates.Contains(item.Id))
            .ExecuteDeleteAsync(ct);
    }
}

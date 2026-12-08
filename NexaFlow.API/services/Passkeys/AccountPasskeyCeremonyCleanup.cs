using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Passkeys;

public static class AccountPasskeyCeremonyCleanup
{
    private const int MaximumBatchSize = 100;

    public static async Task<int> DeleteExpiredBatchAsync(
        AppDbContext db,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();

        var expiredIds = await db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .Where(x => x.ExpiresAt <= now)
            .OrderBy(x => x.ExpiresAt)
            .Select(x => x.Id)
            .Take(MaximumBatchSize)
            .ToListAsync(ct);

        if (expiredIds.Count == 0)
            return 0;

        return await db.Set<AccountPasskeyCeremony>()
            .Where(x =>
                expiredIds.Contains(x.Id) &&
                x.ExpiresAt <= now)
            .ExecuteDeleteAsync(ct);
    }
}

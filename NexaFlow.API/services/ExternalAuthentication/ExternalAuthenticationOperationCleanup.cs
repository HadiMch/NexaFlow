using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationCleanup(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public const int MaximumBatchSize = 100;

    public async Task<int> DeleteExpiredBatchAsync(
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();

        var identifiers = await db.ExternalAuthenticationOperations
            .AsNoTracking()
            .Where(x => x.ExpiresAt <= now)
            .OrderBy(x => x.ExpiresAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .Take(MaximumBatchSize)
            .ToListAsync(ct);

        if (identifiers.Count == 0)
            return 0;

        return await db.ExternalAuthenticationOperations
            .Where(x =>
                identifiers.Contains(x.Id) &&
                x.ExpiresAt <= now)
            .ExecuteDeleteAsync(ct);
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaChallengeRetentionService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    private const int BatchSize = 100;

    public async Task<int> CleanupAsync(
        string userId,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "MFA challenge cleanup requires a transaction.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var cutoff = timeProvider.GetUtcNow()
            .UtcDateTime.AddDays(-1);

        var candidates = db.AccountMfaChallenges
            .Where(item =>
                item.UserId == userId &&
                item.ExpiresAt <= cutoff)
            .OrderBy(item => item.ExpiresAt)
            .ThenBy(item => item.Id)
            .Take(BatchSize)
            .Select(item => item.Id);

        return await db.AccountMfaChallenges
            .Where(item =>
                item.UserId == userId &&
                item.ExpiresAt <= cutoff &&
                candidates.Contains(item.Id))
            .ExecuteDeleteAsync(ct);
    }
}

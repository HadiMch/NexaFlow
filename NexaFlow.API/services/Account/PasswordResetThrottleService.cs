using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

internal sealed class PasswordResetThrottleService(
    AppDbContext db)
{
    internal static void ValidateCooldown(TimeSpan cooldown)
    {
        if (cooldown < TimeSpan.FromMinutes(1) ||
            cooldown > TimeSpan.FromMinutes(5))
        {
            throw new ArgumentOutOfRangeException(nameof(cooldown));
        }
    }

    internal async Task<bool> IsThrottledAsync(
        string userId,
        IReadOnlyCollection<PendingPasswordReset> previousRequests,
        DateTime now,
        TimeSpan cooldown,
        CancellationToken cancellationToken)
    {
        if (previousRequests.Any(item =>
            item.ExpiresAt > now))
        {
            return true;
        }

        var cutoff = now.Subtract(cooldown);

        return await db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == userId &&
                item.CreatedAt > cutoff,
                cancellationToken);
    }
}

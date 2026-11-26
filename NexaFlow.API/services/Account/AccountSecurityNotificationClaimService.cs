using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationClaimService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<AccountSecurityNotificationClaim?> ClaimNextAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification claiming requires an independent operation.");
        }

        var settings = options.Value;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var candidate = await db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(notification =>
                    notification.Status ==
                        AccountSecurityNotificationStatus.Pending &&
                    notification.NextAttemptAt <= now &&
                    notification.AttemptCount < settings.MaxAttempts)
                .OrderBy(notification => notification.NextAttemptAt)
                .ThenBy(notification => notification.CreatedAt)
                .ThenBy(notification => notification.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (candidate is null)
            {
                return null;
            }

            var claimTime = timeProvider.GetUtcNow().UtcDateTime;

            var leaseId = Guid.NewGuid();
            var concurrencyStamp = Guid.NewGuid();

            var leaseExpiresAt = claimTime.AddSeconds(
                settings.LeaseDurationSeconds);

            var affectedRows = await db.AccountSecurityNotifications
                .Where(notification =>
                    notification.Id == candidate.Id &&
                    notification.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp &&
                    notification.Status ==
                        AccountSecurityNotificationStatus.Pending &&
                    notification.NextAttemptAt <= claimTime &&
                    notification.AttemptCount < settings.MaxAttempts)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            notification => notification.Status,
                            AccountSecurityNotificationStatus.Processing)
                        .SetProperty(
                            notification => notification.LeaseId,
                            (Guid?)leaseId)
                        .SetProperty(
                            notification => notification.LeaseExpiresAt,
                            (DateTime?)leaseExpiresAt)
                        .SetProperty(
                            notification => notification.LastAttemptAt,
                            (DateTime?)claimTime)
                        .SetProperty(
                            notification => notification.AttemptCount,
                            notification => notification.AttemptCount + 1)
                        .SetProperty(
                            notification => notification.ConcurrencyStamp,
                            concurrencyStamp),
                    cancellationToken);

            if (affectedRows == 0)
            {
                continue;
            }

            return new AccountSecurityNotificationClaim(
                candidate.Id,
                leaseId,
                candidate.UserId,
                candidate.Type,
                candidate.EventId,
                candidate.RecipientEmail,
                candidate.AttemptCount + 1,
                leaseExpiresAt);
        }
    }
}

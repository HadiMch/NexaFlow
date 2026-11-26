using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationRecoveryService(
    AppDbContext db,
    TimeProvider timeProvider,
    AccountSecurityNotificationRetryDelayCalculator retryDelay,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<int> RecoverExpiredAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification recovery requires an independent operation.");
        }

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidates = await db.AccountSecurityNotifications
            .AsNoTracking()
            .Where(item =>
                item.Status ==
                    AccountSecurityNotificationStatus.Processing &&
                item.LeaseId != null &&
                item.LeaseExpiresAt <= now)
            .OrderBy(item => item.LeaseExpiresAt)
            .ThenBy(item => item.Id)
            .Take(settings.BatchSize)
            .ToListAsync(cancellationToken);

        var recoveredCount = 0;

        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var recoveryTime =
                timeProvider.GetUtcNow().UtcDateTime;

            var terminal =
                candidate.AttemptCount >= settings.MaxAttempts;

            var status = terminal
                ? AccountSecurityNotificationStatus.Failed
                : AccountSecurityNotificationStatus.Pending;

            DateTime? failedAt = terminal ? recoveryTime : null;

            var nextAttemptAt = terminal
                ? candidate.NextAttemptAt
                : recoveryTime.Add(retryDelay.Calculate(
                    Math.Max(1, candidate.AttemptCount)));

            if (nextAttemptAt < candidate.CreatedAt)
            {
                nextAttemptAt = candidate.CreatedAt;
            }

            var concurrencyStamp = Guid.NewGuid();

            var affectedRows = await db.AccountSecurityNotifications
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.Status ==
                        AccountSecurityNotificationStatus.Processing &&
                    item.LeaseId == candidate.LeaseId &&
                    item.LeaseExpiresAt <= recoveryTime &&
                    item.AttemptCount == candidate.AttemptCount &&
                    item.ConcurrencyStamp == candidate.ConcurrencyStamp)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.Status, status)
                        .SetProperty(
                            item => item.FailedAt, failedAt)
                        .SetProperty(
                            item => item.NextAttemptAt, nextAttemptAt)
                        .SetProperty(
                            item => item.LeaseId, (Guid?)null)
                        .SetProperty(
                            item => item.LeaseExpiresAt, (DateTime?)null)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            concurrencyStamp),
                    cancellationToken);

            recoveredCount += affectedRows;
        }

        return recoveredCount;
    }
}

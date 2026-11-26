using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationFailureService(
    AppDbContext db,
    TimeProvider timeProvider,
    AccountSecurityNotificationLeaseService leases,
    AccountSecurityNotificationRetryDelayCalculator retryDelay,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<bool> MarkFailedAsync(
        Guid notificationId,
        Guid leaseId,
        bool permanentFailure = false,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification failure handling requires an independent operation.");
        }

        var candidate = await leases
            .OwnedLease(notificationId, leaseId)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        if (candidate is null)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var terminal = permanentFailure ||
            candidate.AttemptCount >= options.Value.MaxAttempts;

        var nextStatus = terminal
            ? AccountSecurityNotificationStatus.Failed
            : AccountSecurityNotificationStatus.Pending;

        DateTime? failedAt = terminal ? now : null;

        var nextAttemptAt = terminal
            ? candidate.NextAttemptAt
            : now.Add(retryDelay.Calculate(Math.Max(1, candidate.AttemptCount)));

        if (nextAttemptAt < candidate.CreatedAt)
        {
            nextAttemptAt = candidate.CreatedAt;
        }

        var concurrencyStamp = Guid.NewGuid();

        var affectedRows = await leases
            .OwnedLease(notificationId, leaseId)
            .Where(item =>
                item.ConcurrencyStamp == candidate.ConcurrencyStamp &&
                item.AttemptCount == candidate.AttemptCount)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        nextStatus)
                    .SetProperty(
                        item => item.FailedAt,
                        failedAt)
                    .SetProperty(
                        item => item.NextAttemptAt,
                        nextAttemptAt)
                    .SetProperty(
                        item => item.LeaseId,
                        (Guid?)null)
                    .SetProperty(
                        item => item.LeaseExpiresAt,
                        (DateTime?)null)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        concurrencyStamp),
                cancellationToken);

        return affectedRows == 1;
    }
}

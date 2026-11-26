using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationReconciliationService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<int> ReconcileAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification reconciliation requires an independent operation.");
        }

        var settings = options.Value;

        var eligible = db.AccountSecurityNotifications
            .Where(item =>
                item.Status ==
                    AccountSecurityNotificationStatus.Pending &&
                item.AttemptCount >= settings.MaxAttempts);

        var candidates = await eligible
            .AsNoTracking()
            .OrderBy(item => item.NextAttemptAt)
            .ThenBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(settings.BatchSize)
            .Select(item => new
            {
                item.Id,
                item.ConcurrencyStamp
            })
            .ToListAsync(cancellationToken);

        var reconciled = 0;

        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var stamp = Guid.NewGuid();

            reconciled += await eligible
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.Status,
                            AccountSecurityNotificationStatus.Failed)
                        .SetProperty(
                            item => item.FailedAt,
                            (DateTime?)now)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            stamp),
                    cancellationToken);
        }

        return reconciled;
    }
}

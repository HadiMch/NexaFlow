using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationRetentionService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<int> DeleteExpiredAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification retention requires an independent operation.");
        }

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var deliveredCutoff =
            now.AddDays(-settings.DeliveredRetentionDays);

        var failedCutoff =
            now.AddDays(-settings.FailedRetentionDays);

        var eligible = db.AccountSecurityNotifications
            .Where(item =>
                (item.Status ==
                    AccountSecurityNotificationStatus.Delivered &&
                 item.DeliveredAt <= deliveredCutoff) ||
                (item.Status ==
                    AccountSecurityNotificationStatus.Failed &&
                 item.FailedAt <= failedCutoff));

        var candidates = await eligible
            .AsNoTracking()
            .OrderBy(item => item.DeliveredAt ?? item.FailedAt)
            .ThenBy(item => item.Id)
            .Take(settings.BatchSize)
            .Select(item => new
            {
                item.Id,
                item.ConcurrencyStamp
            })
            .ToListAsync(cancellationToken);

        var deleted = 0;

        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            deleted += await eligible
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp)
                .ExecuteDeleteAsync(cancellationToken);
        }

        return deleted;
    }
}

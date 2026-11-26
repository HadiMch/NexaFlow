using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationCompletionService(
    AppDbContext db,
    TimeProvider timeProvider,
    AccountSecurityNotificationLeaseService leases)
{
    public async Task<bool> MarkDeliveredAsync(
        Guid notificationId,
        Guid leaseId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Notification completion requires an independent operation.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var concurrencyStamp = Guid.NewGuid();

        var affectedRows = await leases
            .OwnedLease(notificationId, leaseId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        AccountSecurityNotificationStatus.Delivered)
                    .SetProperty(
                        item => item.DeliveredAt,
                        (DateTime?)now)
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

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationLeaseService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public IQueryable<AccountSecurityNotification> OwnedLease(
        Guid notificationId,
        Guid leaseId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(
            notificationId, Guid.Empty);

        ArgumentOutOfRangeException.ThrowIfEqual(
            leaseId, Guid.Empty);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return db.AccountSecurityNotifications
            .Where(notification =>
                notification.Id == notificationId &&
                notification.Status ==
                    AccountSecurityNotificationStatus.Processing &&
                notification.LeaseId == leaseId &&
                notification.LeaseExpiresAt > now);
    }

    public Task<bool> IsOwnedAsync(
        Guid notificationId,
        Guid leaseId,
        CancellationToken cancellationToken = default)
    {
        return OwnedLease(notificationId, leaseId)
            .AnyAsync(cancellationToken);
    }
}

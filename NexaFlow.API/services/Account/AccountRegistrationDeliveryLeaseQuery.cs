using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public static class AccountRegistrationDeliveryLeaseQuery
{
    public static IQueryable<AccountRegistrationDelivery>
        WhereOwnedLease(
            this IQueryable<AccountRegistrationDelivery> query,
            Guid deliveryId,
            Guid leaseId,
            DateTime now)
    {
        return query.Where(item =>
            deliveryId != Guid.Empty &&
            leaseId != Guid.Empty &&
            item.Id == deliveryId &&
            item.Status == AccountRegistrationDeliveryStatus.Processing &&
            item.LeaseId == leaseId &&
            item.LeaseExpiresAt > now &&
            item.LastAttemptAt != null &&
            item.LastAttemptAt <= now);
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryEligibilityService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    internal IQueryable<AccountRegistrationDelivery> OwnedLease(
        AccountRegistrationDeliveryClaim claim,
        DateTime now)
    {
        return db.AccountRegistrationDeliveries
            .AsNoTracking()
            .WhereOwnedLease(
                claim.DeliveryId,
                claim.LeaseId,
                now)
            .Where(item =>
                item.RegistrationId == claim.RegistrationId &&
                item.AttemptCount == claim.AttemptCount &&
                item.LeaseExpiresAt == claim.LeaseExpiresAt);
    }

    internal IQueryable<AccountRegistrationDelivery> EligibleLease(
        AccountRegistrationDeliveryClaim claim,
        DateTime now)
    {
        return OwnedLease(claim, now)
            .WhereRegistrationEligible(now);
    }

    public Task<bool> IsEligibleAsync(
        AccountRegistrationDeliveryClaim claim,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        ct.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return EligibleLease(claim, now).AnyAsync(ct);
    }
}

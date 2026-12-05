using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryCompletionService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> CompleteAsync(
        Guid deliveryId,
        Guid leaseId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery completion requires an independent operation.");
        }

        if (deliveryId == Guid.Empty || leaseId == Guid.Empty)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var affected = await db.AccountRegistrationDeliveries
            .WhereOwnedLease(deliveryId, leaseId, now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.Status,
                    AccountRegistrationDeliveryStatus.Delivered)
                .SetProperty(
                    item => item.DeliveredAt,
                    (DateTime?)now)
                .SetProperty(
                    item => item.ProtectedToken,
                    (string?)null)
                .SetProperty(
                    item => item.LeaseId,
                    (Guid?)null)
                .SetProperty(
                    item => item.LeaseExpiresAt,
                    (DateTime?)null)
                .SetProperty(
                    item => item.ConcurrencyStamp,
                    stamp),
                ct);

        return affected == 1;
    }
}

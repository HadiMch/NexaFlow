using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryFailureService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountRegistrationDeliveryOptions> options)
{
    public async Task<bool> FailAsync(
        Guid deliveryId,
        Guid leaseId,
        bool permanent,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery failure handling requires an independent operation.");
        }

        if (deliveryId == Guid.Empty || leaseId == Guid.Empty)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidate = await db.AccountRegistrationDeliveries
            .AsNoTracking()
            .WhereOwnedLease(deliveryId, leaseId, now)
            .Select(item => new
            {
                item.AttemptCount,
                item.ConcurrencyStamp,
                item.Registration.ExpiresAt
            })
            .SingleOrDefaultAsync(ct);

        if (candidate is null)
        {
            return false;
        }

        now = timeProvider.GetUtcNow().UtcDateTime;

        var settings = options.Value;
        var terminal = permanent ||
            candidate.AttemptCount >= settings.MaxAttempts;

        var nextAttempt = now;

        if (!terminal)
        {
            nextAttempt = now.Add(
                AccountRegistrationDeliveryRetryDelay.Calculate(
                    candidate.AttemptCount, settings));

            terminal = nextAttempt >= candidate.ExpiresAt;
        }

        var query = db.AccountRegistrationDeliveries
            .WhereOwnedLease(deliveryId, leaseId, now)
            .Where(item =>
                item.ConcurrencyStamp == candidate.ConcurrencyStamp &&
                item.AttemptCount == candidate.AttemptCount);

        var stamp = Guid.NewGuid();

        if (terminal)
        {
            return await query.ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.Status,
                    AccountRegistrationDeliveryStatus.Failed)
                .SetProperty(
                    item => item.FailedAt,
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
                ct) == 1;
        }

        return await query.ExecuteUpdateAsync(setters => setters
            .SetProperty(
                item => item.Status,
                AccountRegistrationDeliveryStatus.Pending)
            .SetProperty(
                item => item.NextAttemptAt,
                nextAttempt)
            .SetProperty(
                item => item.LeaseId,
                (Guid?)null)
            .SetProperty(
                item => item.LeaseExpiresAt,
                (DateTime?)null)
            .SetProperty(
                item => item.ConcurrencyStamp,
                stamp),
            ct) == 1;
    }
}

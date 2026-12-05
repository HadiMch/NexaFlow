using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryRecoveryService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountRegistrationDeliveryOptions> options)
{
    public async Task<int> RecoverExpiredAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery recovery requires an independent operation.");
        }

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidates = await db.AccountRegistrationDeliveries
            .AsNoTracking()
            .Where(item =>
                item.Status == AccountRegistrationDeliveryStatus.Processing &&
                item.LeaseExpiresAt <= now)
            .OrderBy(item => item.LeaseExpiresAt)
            .ThenBy(item => item.Id)
            .Take(settings.BatchSize)
            .Select(item => new
            {
                item.Id,
                item.LeaseId,
                item.ConcurrencyStamp,
                item.AttemptCount
            })
            .ToListAsync(ct);

        var recovered = 0;

        foreach (var candidate in candidates)
        {
            ct.ThrowIfCancellationRequested();

            now = timeProvider.GetUtcNow().UtcDateTime;

            var nextAttempt = now.Add(
                AccountRegistrationDeliveryRetryDelay.Calculate(
                    candidate.AttemptCount, settings));

            var eligibleIds = db.AccountRegistrationDeliveries
                .WhereRegistrationEligible(now)
                .Select(item => item.Id);

            var query = db.AccountRegistrationDeliveries
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.Status == AccountRegistrationDeliveryStatus.Processing &&
                    item.LeaseId == candidate.LeaseId &&
                    item.LeaseExpiresAt <= now &&
                    item.ConcurrencyStamp == candidate.ConcurrencyStamp &&
                    item.AttemptCount == candidate.AttemptCount);

            var stamp = Guid.NewGuid();

            var affected = await query
                .Where(item => !eligibleIds.Contains(item.Id))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status,
                        AccountRegistrationDeliveryStatus.Cancelled)
                    .SetProperty(item => item.CancelledAt, (DateTime?)now)
                    .SetProperty(item => item.ProtectedToken, (string?)null)
                    .SetProperty(item => item.LeaseId, (Guid?)null)
                    .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                    .SetProperty(item => item.ConcurrencyStamp, stamp),
                    ct);

            if (affected == 0)
            {
                affected = await query
                    .WhereRegistrationEligible(now)
                    .Where(item =>
                        item.AttemptCount >= settings.MaxAttempts ||
                        item.Registration.ExpiresAt <= nextAttempt)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status,
                            AccountRegistrationDeliveryStatus.Failed)
                        .SetProperty(item => item.FailedAt, (DateTime?)now)
                        .SetProperty(item => item.ProtectedToken, (string?)null)
                        .SetProperty(item => item.LeaseId, (Guid?)null)
                        .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                        .SetProperty(item => item.ConcurrencyStamp, stamp),
                        ct);
            }

            if (affected == 0)
            {
                affected = await query
                    .WhereRegistrationEligible(now)
                    .Where(item =>
                        item.AttemptCount < settings.MaxAttempts &&
                        item.Registration.ExpiresAt > nextAttempt)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status,
                            AccountRegistrationDeliveryStatus.Pending)
                        .SetProperty(item => item.NextAttemptAt, nextAttempt)
                        .SetProperty(item => item.LeaseId, (Guid?)null)
                        .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                        .SetProperty(item => item.ConcurrencyStamp, stamp),
                        ct);
            }

            recovered += affected;
        }

        return recovered;
    }
}

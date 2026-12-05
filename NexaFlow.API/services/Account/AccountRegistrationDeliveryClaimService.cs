using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryClaimService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountRegistrationDeliveryOptions> options)
{
    public async Task<AccountRegistrationDeliveryClaim?>
        ClaimNextAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery claiming requires an independent operation.");
        }

        var settings = options.Value;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var candidate = await db.AccountRegistrationDeliveries
                .AsNoTracking()
                .WhereRegistrationEligible(now)
                .Where(item =>
                    item.Status ==
                        AccountRegistrationDeliveryStatus.Pending &&
                    item.NextAttemptAt <= now &&
                    item.CreatedAt <= now &&
                    (item.LastAttemptAt == null ||
                        item.LastAttemptAt <= now) &&
                    item.AttemptCount < settings.MaxAttempts)
                .OrderBy(item => item.NextAttemptAt)
                .ThenBy(item => item.CreatedAt)
                .ThenBy(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.RegistrationId,
                    item.ConcurrencyStamp,
                    item.AttemptCount
                })
                .FirstOrDefaultAsync(ct);

            if (candidate is null)
            {
                return null;
            }

            var claimTime = timeProvider.GetUtcNow().UtcDateTime;

            var leaseId = Guid.NewGuid();
            var stamp = Guid.NewGuid();

            var leaseExpiresAt = claimTime.AddSeconds(
                settings.LeaseDurationSeconds);

            var affected = await db.AccountRegistrationDeliveries
                .WhereRegistrationEligible(claimTime)
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp &&
                    item.Status ==
                        AccountRegistrationDeliveryStatus.Pending &&
                    item.NextAttemptAt <= claimTime &&
                    item.AttemptCount < settings.MaxAttempts &&
                    item.CreatedAt <= claimTime &&
                    (item.LastAttemptAt == null ||
                        item.LastAttemptAt <= claimTime))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.Status,
                            AccountRegistrationDeliveryStatus.Processing)
                        .SetProperty(
                            item => item.LeaseId,
                            (Guid?)leaseId)
                        .SetProperty(
                            item => item.LeaseExpiresAt,
                            (DateTime?)leaseExpiresAt)
                        .SetProperty(
                            item => item.LastAttemptAt,
                            (DateTime?)claimTime)
                        .SetProperty(
                            item => item.AttemptCount,
                            item => item.AttemptCount + 1)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            stamp),
                    ct);

            if (affected == 0)
            {
                // Avoid spinning if the clock moved backwards.
                if (claimTime < now)
                {
                    return null;
                }

                continue;
            }

            return new AccountRegistrationDeliveryClaim(
                candidate.Id,
                candidate.RegistrationId,
                leaseId,
                candidate.AttemptCount + 1,
                leaseExpiresAt);
        }
    }
}

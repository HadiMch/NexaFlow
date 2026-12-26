using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryReconciliationService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AccountRegistrationDeliveryOptions> options)
{
    public async Task<int> ReconcileAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery reconciliation requires an independent operation.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var eligibleIds = db.AccountRegistrationDeliveries
            .WhereRegistrationEligible(now)
            .Select(item => item.Id);

        var candidates = await db.AccountRegistrationDeliveries
            .AsNoTracking()
            .Where(item =>
                item.Status == AccountRegistrationDeliveryStatus.Pending &&
                item.CreatedAt <= now &&
                !eligibleIds.Contains(item.Id))
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => new
            {
                item.Id,
                item.ConcurrencyStamp
            })
            .ToListAsync(ct);

        var reconciled = 0;

        foreach (var candidate in candidates)
        {
            ct.ThrowIfCancellationRequested();

            var currentTime = timeProvider.GetUtcNow().UtcDateTime;
            var stamp = Guid.NewGuid();

            var currentEligibleIds = db.AccountRegistrationDeliveries
                .WhereRegistrationEligible(currentTime)
                .Select(item => item.Id);

            reconciled += await db.AccountRegistrationDeliveries
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.ConcurrencyStamp == candidate.ConcurrencyStamp &&
                    item.Status == AccountRegistrationDeliveryStatus.Pending &&
                    item.CreatedAt <= currentTime &&
                    !currentEligibleIds.Contains(item.Id))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status,
                        AccountRegistrationDeliveryStatus.Cancelled)
                    .SetProperty(item => item.CancelledAt,
                        (DateTime?)currentTime)
                    .SetProperty(item => item.ProtectedToken, (string?)null)
                    .SetProperty(item => item.ConcurrencyStamp, stamp),
                    ct);
        }

        return reconciled;
    }
}

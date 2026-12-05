using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryRetentionService(
    AppDbContext db,
    IOptions<AccountRegistrationDeliveryOptions> options,
    TimeProvider timeProvider)
{
    public async Task<int> DeleteExpiredAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration delivery retention requires an independent operation.");
        }

        var cutoff = timeProvider.GetUtcNow().UtcDateTime
            .AddDays(-options.Value.TerminalRetentionDays);

        var eligible = db.AccountRegistrationDeliveries
            .Where(item =>
                item.ProtectedToken == null &&
                item.LeaseId == null &&
                item.LeaseExpiresAt == null &&
                (
                    (item.Status ==
                        AccountRegistrationDeliveryStatus.Delivered &&
                     item.DeliveredAt <= cutoff) ||
                    (item.Status ==
                        AccountRegistrationDeliveryStatus.Failed &&
                     item.FailedAt <= cutoff) ||
                    (item.Status ==
                        AccountRegistrationDeliveryStatus.Cancelled &&
                     item.CancelledAt <= cutoff)
                ));

        var ids = await eligible
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => item.Id)
            .ToListAsync(ct);

        if (ids.Count == 0)
        {
            return 0;
        }

        return await eligible
            .Where(item => ids.Contains(item.Id))
            .ExecuteDeleteAsync(ct);
    }
}

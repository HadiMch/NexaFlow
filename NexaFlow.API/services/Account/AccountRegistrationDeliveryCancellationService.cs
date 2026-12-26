using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryCancellationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<int> CancelAsync(
        string userId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450)
        {
            throw new ArgumentException(
                "A valid account identifier is required.",
                nameof(userId));
        }

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Registration delivery cancellation requires a transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        return await db.AccountRegistrationDeliveries
            .Where(item =>
                item.Registration.UserId == userId &&
                (item.Status ==
                    AccountRegistrationDeliveryStatus.Pending ||
                 item.Status ==
                    AccountRegistrationDeliveryStatus.Processing))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        AccountRegistrationDeliveryStatus.Cancelled)
                    .SetProperty(
                        item => item.CancelledAt,
                        item => (DateTime?)(
                            item.LastAttemptAt.HasValue &&
                            item.LastAttemptAt.Value > now
                                ? item.LastAttemptAt.Value
                                : item.CreatedAt > now
                                    ? item.CreatedAt
                                    : now))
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
    }
}

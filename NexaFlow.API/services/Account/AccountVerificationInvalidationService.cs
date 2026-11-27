using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Account;

public sealed class AccountVerificationInvalidationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task InvalidateAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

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
                "Verification request invalidation requires " +
                "an active database transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var emailChangeStamp = Guid.NewGuid();
        var passwordResetStamp = Guid.NewGuid();

        await db.PendingEmailChanges
            .Where(item =>
                item.UserId == userId &&
                item.ConsumedAt == null &&
                item.CancelledAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.CancelledAt,
                        item => (DateTime?)(
                            now < item.CreatedAt
                                ? item.CreatedAt
                                : now))
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        emailChangeStamp),
                cancellationToken);

        await db.PendingPasswordResets
            .Where(item =>
                item.UserId == userId &&
                item.ConsumedAt == null &&
                item.CancelledAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.CancelledAt,
                        item => (DateTime?)(
                            now < item.CreatedAt
                                ? item.CreatedAt
                                : now))
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        passwordResetStamp),
                cancellationToken);
    }
}

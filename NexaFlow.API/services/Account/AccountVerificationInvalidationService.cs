using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;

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

        // Revoke persisted sessions within the same transaction
        // as the sensitive account security change.
        await db.AccountSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        session => session.RevokedAt,
                        session => (DateTime?)(
                            now < session.CreatedAt
                                ? session.CreatedAt
                                : now))
                    .SetProperty(
                        session => session.RevocationReason,
                        AccountSessionRevocationReasons.SecurityChange),
                cancellationToken);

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

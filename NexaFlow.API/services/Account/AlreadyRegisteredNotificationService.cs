using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AlreadyRegisteredNotificationService(
    AppDbContext db,
    AccountSecurityNotificationOutboxWriter outbox,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan Cooldown =
        TimeSpan.FromHours(24);

    public async Task<bool> TryEnqueueAsync(
        string normalizedEmail,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active database transaction is required.");
        }

        if (Microsoft.EntityFrameworkCore.Storage
            .DbContextTransactionExtensions
            .GetDbTransaction(db.Database.CurrentTransaction)
            .IsolationLevel != System.Data.IsolationLevel.ReadCommitted)
        {
            throw new InvalidOperationException(
                "Notification cooldown requires Read Committed isolation.");
        }

        var lockKey =
            $"NexaFlow:AlreadyRegistered:{normalizedEmail}";

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            ct);

        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.NormalizedEmail == normalizedEmail &&
                item.EmailConfirmed &&
                item.IsActive,
                ct);

        if (user is null ||
            string.IsNullOrWhiteSpace(user.Email) ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            return false;
        }

        var cutoff =
            timeProvider.GetUtcNow().UtcDateTime - Cooldown;

        var recentlyRequested =
            await db.AccountSecurityNotifications
                .AsNoTracking()
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered &&
                    (item.CreatedAt > cutoff ||
                     item.DeliveredAt > cutoff ||
                     item.FailedAt > cutoff ||
                     item.Status == AccountSecurityNotificationStatus.Pending ||
                     item.Status == AccountSecurityNotificationStatus.Processing),
                    ct);

        if (recentlyRequested)
        {
            return false;
        }

        await outbox.EnqueueAlreadyRegisteredAsync(
            user.Id,
            user.Email,
            ct);

        return true;
    }
}
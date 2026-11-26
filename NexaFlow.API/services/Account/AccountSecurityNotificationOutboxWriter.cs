using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationOutboxWriter(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<Guid> EnqueueEmailChangedAsync(
        PendingEmailChange request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active database transaction is required.");
        }

        if (request.Id == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid security event identifier is required.",
                nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.UserId) ||
            request.UserId.Length > 450)
        {
            throw new ArgumentException(
                "A valid account identifier is required.",
                nameof(request));
        }

        if (!EmailAddressValidator.IsValid(
                request.OriginalEmail))
        {
            throw new ArgumentException(
                "A valid original email address is required.",
                nameof(request));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var notification = new AccountSecurityNotification
        {
            UserId = request.UserId,

            Type =
                AccountSecurityNotificationType.EmailChanged,

            EventId = request.Id,

            RecipientEmail = request.OriginalEmail,

            Status =
                AccountSecurityNotificationStatus.Pending,

            CreatedAt = now,

            NextAttemptAt = now,

            AttemptCount = 0
        };

        db.AccountSecurityNotifications.Add(notification);

        await db.SaveChangesAsync(
            cancellationToken);

        return notification.Id;
    }
}
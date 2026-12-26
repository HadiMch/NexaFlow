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

        return await EnqueueAsync(
            AccountSecurityNotificationType.EmailChanged,
            request.Id,
            request.UserId,
            request.OriginalEmail,
            cancellationToken);
    }

    public async Task<Guid> EnqueuePasswordResetAsync(
        PendingPasswordReset request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await EnqueueAsync(
            AccountSecurityNotificationType.PasswordReset,
            request.Id,
            request.UserId,
            request.OriginalEmail,
            cancellationToken);
    }

    public Task<Guid> EnqueuePasswordChangedAsync(
        Guid eventId,
        string userId,
        string recipientEmail,
        CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(
            AccountSecurityNotificationType.PasswordChanged,
            eventId,
            userId,
            recipientEmail,
            cancellationToken);
    }

    public Task<Guid> EnqueueMfaChangedAsync(
        AccountSecurityEvent securityEvent,
        string recipientEmail,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(securityEvent);

        var type = securityEvent.Type switch
        {
            AccountSecurityEventType.MfaEnabled =>
                AccountSecurityNotificationType.MfaEnabled,

            AccountSecurityEventType.MfaDisabled =>
                AccountSecurityNotificationType.MfaDisabled,

            AccountSecurityEventType.MfaRecoveryCodesRegenerated =>
                AccountSecurityNotificationType.MfaRecoveryCodesRegenerated,

            _ => throw new ArgumentOutOfRangeException(
                nameof(securityEvent))
        };

        return EnqueueAsync(
            type,
            securityEvent.Id,
            securityEvent.UserId,
            recipientEmail,
            cancellationToken);
    }

    internal Task<Guid> EnqueueAlreadyRegisteredAsync(
        string userId,
        string recipientEmail,
        CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(
            AccountSecurityNotificationType.AlreadyRegistered,
            Guid.NewGuid(),
            userId,
            recipientEmail,
            cancellationToken);
    }

    internal Task<Guid> EnqueueWorkspaceOwnershipRequestedAsync(
        Guid transferId,
        string recipientUserId,
        string recipientEmail,
        CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(
            AccountSecurityNotificationType.WorkspaceOwnershipRequested,
            transferId,
            recipientUserId,
            recipientEmail,
            cancellationToken);
    }

    private async Task<Guid> EnqueueAsync(
        AccountSecurityNotificationType type,
        Guid eventId,
        string userId,
        string recipientEmail,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active database transaction is required.");
        }

        if (eventId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid security event identifier is required.",
                nameof(eventId));
        }

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450)
        {
            throw new ArgumentException(
                "A valid account identifier is required.",
                nameof(userId));
        }

        if (!EmailAddressValidator.IsValid(recipientEmail))
        {
            throw new ArgumentException(
                "A valid recipient email address is required.",
                nameof(recipientEmail));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var notification = new AccountSecurityNotification
        {
            UserId = userId,
            Type = type,
            EventId = eventId,
            RecipientEmail = recipientEmail,
            Status = AccountSecurityNotificationStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now,
            AttemptCount = 0
        };

        db.AccountSecurityNotifications.Add(notification);

        await db.SaveChangesAsync(cancellationToken);

        return notification.Id;
    }
}

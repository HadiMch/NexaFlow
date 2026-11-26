using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed record AccountSecurityNotificationClaim(
    Guid NotificationId,
    Guid LeaseId,
    string UserId,
    AccountSecurityNotificationType Type,
    Guid EventId,
    string RecipientEmail,
    int AttemptCount,
    DateTime LeaseExpiresAt);

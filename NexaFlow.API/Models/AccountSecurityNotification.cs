namespace NexaFlow.API.Models;

public sealed class AccountSecurityNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public AccountSecurityNotificationType Type { get; set; }

    public Guid EventId { get; set; }

    public string RecipientEmail { get; set; } = string.Empty;

    public AccountSecurityNotificationStatus Status { get; set; } =
        AccountSecurityNotificationStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime NextAttemptAt { get; set; }

    public int AttemptCount { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public DateTime? FailedAt { get; set; }

    public Guid? LeaseId { get; set; }

    public DateTime? LeaseExpiresAt { get; set; }

    public Guid ConcurrencyStamp { get; set; } =
        Guid.NewGuid();
}
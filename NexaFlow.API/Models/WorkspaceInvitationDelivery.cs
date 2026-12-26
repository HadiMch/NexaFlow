namespace NexaFlow.API.Models;

public sealed class WorkspaceInvitationDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InvitationId { get; set; }

    public WorkspaceInvitation Invitation { get; set; } = null!;

    public string? ProtectedToken { get; set; }

    public WorkspaceInvitationDeliveryStatus Status { get; set; } =
        WorkspaceInvitationDeliveryStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime NextAttemptAt { get; set; }

    public int AttemptCount { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public Guid? LeaseId { get; set; }

    public DateTime? LeaseExpiresAt { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public DateTime? FailedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

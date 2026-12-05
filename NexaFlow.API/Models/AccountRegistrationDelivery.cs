namespace NexaFlow.API.Models;

public sealed class AccountRegistrationDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RegistrationId { get; set; }

    public PendingAccountRegistration Registration { get; set; } = null!;

    public string? ProtectedToken { get; set; }

    public AccountRegistrationDeliveryStatus Status { get; set; } =
        AccountRegistrationDeliveryStatus.Pending;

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

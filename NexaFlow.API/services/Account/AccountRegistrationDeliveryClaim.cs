namespace NexaFlow.API.Services.Account;

public sealed record AccountRegistrationDeliveryClaim(
    Guid DeliveryId,
    Guid RegistrationId,
    Guid LeaseId,
    int AttemptCount,
    DateTime LeaseExpiresAt);

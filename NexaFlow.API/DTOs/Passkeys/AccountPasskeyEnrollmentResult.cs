namespace NexaFlow.API.DTOs.Passkeys;

public sealed record AccountPasskeyEnrollmentResult(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt);

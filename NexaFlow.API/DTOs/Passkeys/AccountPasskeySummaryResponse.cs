namespace NexaFlow.API.DTOs.Passkeys;

public sealed record AccountPasskeySummaryResponse(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt);

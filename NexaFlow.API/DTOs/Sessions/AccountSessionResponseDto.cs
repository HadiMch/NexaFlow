namespace NexaFlow.API.DTOs.Sessions;

public sealed record AccountSessionResponseDto(
    Guid Id,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime LastSeenAt,
    string? UserAgent,
    bool IsCurrent);

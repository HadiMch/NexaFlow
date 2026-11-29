namespace NexaFlow.API.DTOs.SecurityActivity;

public sealed record AccountSecurityEventResponseDto(
    Guid Id,
    string Type,
    DateTime OccurredAt,
    string? UserAgent,
    int? AffectedSessionCount);

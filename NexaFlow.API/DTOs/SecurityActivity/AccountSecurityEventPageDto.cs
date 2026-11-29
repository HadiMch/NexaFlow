namespace NexaFlow.API.DTOs.SecurityActivity;

public sealed record AccountSecurityEventPageDto(
    IReadOnlyList<AccountSecurityEventResponseDto> Items,
    int Page,
    int PageSize,
    bool HasMore);

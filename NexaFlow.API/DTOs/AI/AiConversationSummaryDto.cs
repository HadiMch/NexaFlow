namespace NexaFlow.API.DTOs.AI;

public sealed record AiConversationSummaryDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int MessageCount);

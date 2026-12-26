namespace NexaFlow.API.DTOs.AI;

public sealed record AiConversationPageDto(
    IReadOnlyList<AiConversationSummaryDto> Items,
    bool HasMore,
    DateTime? NextUpdatedAt,
    Guid? NextId);

namespace NexaFlow.API.DTOs.AI;

public sealed record AiConversationDetailDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<AiConversationMessageDto> Messages);

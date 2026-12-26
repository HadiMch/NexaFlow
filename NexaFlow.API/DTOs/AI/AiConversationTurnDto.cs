namespace NexaFlow.API.DTOs.AI;

public sealed record AiConversationTurnDto(
    Guid ConversationId,
    AiConversationMessageDto UserMessage,
    AiConversationMessageDto AssistantMessage,
    string Title,
    DateTime UpdatedAt);

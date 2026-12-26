using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

public sealed record AiConversationGenerationSnapshot(
    Guid ConversationId,
    Guid ConcurrencyStamp,
    int LastSequence,
    IReadOnlyList<ChatHistoryMessageDto> History);

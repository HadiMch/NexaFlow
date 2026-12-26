namespace NexaFlow.API.DTOs.AI;

public sealed record AiConversationMessageDto(
    Guid Id,
    int Sequence,
    string Role,
    string Content,
    string? Model,
    DateTime CreatedAt);

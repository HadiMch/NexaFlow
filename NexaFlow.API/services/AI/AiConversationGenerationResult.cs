using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

public enum AiConversationGenerationStatus
{
    Completed = 1,
    NotFound = 2,
    Busy = 3,
    CapacityReached = 4,
    Conflict = 5,
    InvalidRequest = 6,
    Disabled = 7
}

public sealed record AiConversationGenerationResult(
    AiConversationGenerationStatus Status,
    AiConversationTurnDto? Turn = null);

namespace NexaFlow.API.Services.AI;

public enum AiConversationGenerationClaimStatus
{
    Acquired = 1,
    NotFound = 2,
    Busy = 3,
    AlreadyCompleted = 4,
    CapacityReached = 5
}

public sealed record AiConversationGenerationClaimResult(
    AiConversationGenerationClaimStatus Status,
    Guid? LeaseId = null,
    DateTime? ExpiresAt = null);

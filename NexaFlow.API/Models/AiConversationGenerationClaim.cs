namespace NexaFlow.API.Models;

public sealed class AiConversationGenerationClaim
{
    public Guid ConversationId { get; set; }

    public Guid RequestId { get; set; }

    public Guid LeaseId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public AiConversation Conversation { get; set; } = null!;
}

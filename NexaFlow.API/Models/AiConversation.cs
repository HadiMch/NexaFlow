namespace NexaFlow.API.Models;

public sealed class AiConversation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public Guid WorkspaceId { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool HasCustomTitle { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public ApplicationUser User { get; set; } = null!;

    public Workspace Workspace { get; set; } = null!;

    public ICollection<AiConversationMessage> Messages { get; set; }
        = new List<AiConversationMessage>();
}

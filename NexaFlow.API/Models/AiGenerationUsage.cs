namespace NexaFlow.API.Models;

public sealed class AiGenerationUsage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public Guid WorkspaceId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid RequestId { get; set; }

    public Guid LeaseId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string Status { get; set; } = "Reserved";

    public string? Model { get; set; }

    public int? PromptTokens { get; set; }

    public int? CompletionTokens { get; set; }

    public bool BusinessContextRequested { get; set; }
}

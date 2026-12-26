namespace NexaFlow.API.DTOs.Workspaces;

public sealed class WorkspaceResponseDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string LifecycleStatus { get; set; } = "Active";

    public DateTime? DeletionRequestedAt { get; set; }

    public DateTime? PurgeEligibleAt { get; set; }
}

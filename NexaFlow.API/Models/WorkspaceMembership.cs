
using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Models;

public class WorkspaceMembership
{
    public Guid WorkspaceId { get; set; }

    public Workspace Workspace { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [MaxLength(240)]
    public string? NormalizedWorkspaceName { get; set; }
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Member;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

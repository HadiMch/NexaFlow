using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class AddWorkspaceMemberDto
{
    [Required]
    public string UserId { get; set; } = string.Empty;
}

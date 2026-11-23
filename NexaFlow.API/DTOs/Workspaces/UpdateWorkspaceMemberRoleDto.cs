
using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class UpdateWorkspaceMemberRoleDto
{
    [Required]
    [StringLength(16)]
    public string Role { get; set; } = string.Empty;
}

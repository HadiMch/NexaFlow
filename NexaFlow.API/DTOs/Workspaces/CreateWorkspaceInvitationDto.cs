using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class CreateWorkspaceInvitationDto
{
    [Required]
    [MaxLength(254)]
    public string? Email { get; set; }
}

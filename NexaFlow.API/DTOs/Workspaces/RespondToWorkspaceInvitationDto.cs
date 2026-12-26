using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class RespondToWorkspaceInvitationDto
{
    [Required]
    [StringLength(43, MinimumLength = 43)]
    public string? Token { get; set; }

    [Required]
    public bool? Accept { get; set; }
}

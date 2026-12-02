using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class CreateWorkspaceOwnershipTransferDto
{
    [Required]
    [StringLength(450)]
    public string RecipientUserId { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;
}

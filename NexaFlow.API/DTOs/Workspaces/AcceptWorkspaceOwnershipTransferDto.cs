using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Workspaces;

public sealed class AcceptWorkspaceOwnershipTransferDto
{
    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;
}

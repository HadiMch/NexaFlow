using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Passkeys;

public sealed class AccountPasskeyRenameRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}

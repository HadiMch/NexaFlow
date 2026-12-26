using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Mfa;

public sealed class AccountMfaManagementRequest
{
    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string Code { get; set; } = string.Empty;

    public bool UseRecoveryCode { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Mfa;

public sealed class AccountMfaLoginRequest
{
    [Required]
    [StringLength(43, MinimumLength = 43)]
    public string ChallengeToken { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string Code { get; set; } = string.Empty;

    public bool UseRecoveryCode { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Mfa;

public sealed class AccountMfaConfirmationRequest
{
    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public string Code { get; set; } = string.Empty;
}

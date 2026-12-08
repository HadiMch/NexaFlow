using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Mfa;

public sealed class AccountMfaEnrollmentRequest
{
    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;
}

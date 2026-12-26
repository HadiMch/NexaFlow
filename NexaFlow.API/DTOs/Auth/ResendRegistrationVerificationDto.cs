using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Auth;

public sealed class ResendRegistrationVerificationDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

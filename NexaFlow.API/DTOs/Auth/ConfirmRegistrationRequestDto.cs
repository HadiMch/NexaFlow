using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Auth;

public sealed class ConfirmRegistrationRequestDto
{
    public Guid RequestId { get; set; }

    [Required]
    [StringLength(4096)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 14)]
    public string Password { get; set; } = string.Empty;
}

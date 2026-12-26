using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Auth;

public sealed class RegisterRequestDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 14)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 14)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(120)]
    public string? WorkspaceName { get; set; }
}

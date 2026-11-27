using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class ConfirmPasswordResetDto
{
    [Required]
    [StringLength(128)]
    public string RequestId { get; init; } = string.Empty;

    [Required]
    [StringLength(4096)]
    public string Token { get; init; } = string.Empty;

    [Required]
    [StringLength(256, MinimumLength = 14)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(256)]
    [Compare(nameof(NewPassword))]
    public string ConfirmNewPassword { get; init; } = string.Empty;
}

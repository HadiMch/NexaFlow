using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class ChangePasswordDto
{
    [Required]
    [StringLength(256)]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(256, MinimumLength = 14)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(256)]
    [Compare(nameof(NewPassword))]
    public string ConfirmNewPassword { get; init; } = string.Empty;
}
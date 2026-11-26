using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class RequestPasswordResetDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;
}

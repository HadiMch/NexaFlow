using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class ConfirmEmailChangeDto
{
    [Required]
    [MaxLength(128)]
    public string RequestId { get; set; } = string.Empty;

    [Required]
    [MaxLength(4096)]
    public string Token { get; set; } = string.Empty;
}
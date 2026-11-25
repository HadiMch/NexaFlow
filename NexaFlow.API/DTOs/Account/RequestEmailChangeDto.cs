using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class RequestEmailChangeDto
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string NewEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;
}
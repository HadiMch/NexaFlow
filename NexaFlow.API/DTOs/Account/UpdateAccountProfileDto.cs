using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class UpdateAccountProfileDto
{
    [StringLength(100)]
    public string? FirstName { get; init; }

    [StringLength(100)]
    public string? LastName { get; init; }

    [StringLength(100)]
    public string? DisplayName { get; init; }
}

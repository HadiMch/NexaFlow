namespace NexaFlow.API.DTOs.Account;

public sealed class AccountProfileDto
{
    public string Id { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? FirstName { get; init; }

    public string? LastName { get; init; }

    public string? DisplayName { get; init; }

    public bool HasProfilePhoto { get; init; }

    public DateTime? ProfilePhotoUpdatedAt { get; init; }

    public bool EmailConfirmed { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? LastLoginAt { get; init; }
}
namespace NexaFlow.API.DTOs.Auth;

public sealed class AuthenticatedUserDto
{
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }

    public bool HasProfilePhoto { get; set; }

    public DateTime? ProfilePhotoUpdatedAt { get; set; }

    public string SessionId { get; set; } = string.Empty;

    public Guid? PreferredWorkspaceId { get; set; }

    public IReadOnlyList<UserWorkspaceDto> Workspaces { get; set; }
        = [];
}

public sealed class UserWorkspaceDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}
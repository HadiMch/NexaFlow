
namespace NexaFlow.API.DTOs.Workspaces;

public sealed class WorkspaceMemberResponseDto
{
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime JoinedAt { get; set; }
}

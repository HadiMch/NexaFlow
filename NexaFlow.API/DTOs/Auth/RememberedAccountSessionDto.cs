namespace NexaFlow.API.DTOs.Auth;

public sealed class RememberedAccountSessionDto
{
    public string SessionId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public DateTime ExpiresAt { get; init; }
}

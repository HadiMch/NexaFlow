namespace NexaFlow.API.DTOs;

public sealed class CustomerResponseDto
{
    public int Id { get; init; }

    public Guid? WorkspaceId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public int ActivityCount { get; init; }
}

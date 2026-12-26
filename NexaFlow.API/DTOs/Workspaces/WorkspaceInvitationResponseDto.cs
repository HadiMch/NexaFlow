namespace NexaFlow.API.DTOs.Workspaces;

public sealed record WorkspaceInvitationResponseDto(
    Guid Id,
    string RecipientEmail,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string Status,
    string? DeliveryStatus = null,
    DateTime? DeliveredAt = null);

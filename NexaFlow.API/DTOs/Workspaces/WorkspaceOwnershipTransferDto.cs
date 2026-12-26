namespace NexaFlow.API.DTOs.Workspaces;

public sealed record WorkspaceOwnershipTransferDto(
    Guid Id,
    Guid WorkspaceId,
    string WorkspaceName,
    string RequestedByUserId,
    string RecipientUserId,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsExpired,
    string? RecipientEmail = null);

namespace NexaFlow.API.DTOs.Workspaces;

public sealed record WorkspaceInvitationPreviewDto(
    Guid InvitationId,
    string WorkspaceName,
    DateTime ExpiresAt,
    bool AlreadyMember);

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceInvitationDeliveryClaim(
    Guid DeliveryId,
    Guid InvitationId,
    Guid LeaseId,
    int AttemptCount,
    DateTime LeaseExpiresAt);

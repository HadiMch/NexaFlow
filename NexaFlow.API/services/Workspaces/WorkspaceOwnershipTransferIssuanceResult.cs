namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceOwnershipTransferIssuanceStatus
{
    Created,
    InvalidRequest,
    Forbidden,
    PendingTransferExists,
    Conflict
}

public sealed record WorkspaceOwnershipTransferIssuanceResult(
    WorkspaceOwnershipTransferIssuanceStatus Status,
    Guid? TransferId = null,
    DateTime? ExpiresAt = null);

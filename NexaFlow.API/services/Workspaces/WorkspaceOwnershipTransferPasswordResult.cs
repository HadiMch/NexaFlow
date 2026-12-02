namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceOwnershipTransferPasswordStatus
{
    Verified,
    InvalidRequest,
    VerificationFailed,
    AccountLocked
}

public sealed record WorkspaceOwnershipTransferPasswordResult(
    WorkspaceOwnershipTransferPasswordStatus Status,
    string? SecurityStamp = null);

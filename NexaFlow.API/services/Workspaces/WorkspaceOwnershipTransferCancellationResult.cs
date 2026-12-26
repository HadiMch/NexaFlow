namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceOwnershipTransferCancellationResult
{
    Cancelled,
    InvalidRequest,
    Forbidden,
    Unavailable,
    Conflict
}

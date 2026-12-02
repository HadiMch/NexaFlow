namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceOwnershipTransferProtectedIssuanceResult(
    WorkspaceOwnershipTransferPasswordStatus PasswordStatus,
    WorkspaceOwnershipTransferIssuanceResult? Issuance = null);

public sealed record WorkspaceOwnershipTransferProtectedResponseResult(
    WorkspaceOwnershipTransferPasswordStatus PasswordStatus,
    WorkspaceOwnershipTransferResponseResult? Response = null);

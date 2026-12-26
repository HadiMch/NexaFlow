namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferProtectedIssuanceService(
    WorkspaceOwnershipTransferPasswordService passwords,
    WorkspaceOwnershipTransferIssuanceService issuance)
{
    public async Task<WorkspaceOwnershipTransferProtectedIssuanceResult>
        IssueAsync(
            Guid workspaceId,
            string? ownerId,
            string? recipientId,
            string? password,
            Guid sessionId,
            CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, ownerId, recipientId))
        {
            return new(
                WorkspaceOwnershipTransferPasswordStatus.InvalidRequest);
        }

        var confirmation = await passwords.VerifyAsync(
            ownerId, password, ct);

        if (confirmation.Status !=
                WorkspaceOwnershipTransferPasswordStatus.Verified ||
            string.IsNullOrWhiteSpace(confirmation.SecurityStamp))
        {
            return new(
                confirmation.Status ==
                    WorkspaceOwnershipTransferPasswordStatus.Verified
                    ? WorkspaceOwnershipTransferPasswordStatus.VerificationFailed
                    : confirmation.Status);
        }

        var result = await issuance.IssueAsync(
            workspaceId,
            ownerId,
            recipientId,
            ct,
            expectedSecurityStamp: confirmation.SecurityStamp,
            sessionId: sessionId);

        return new(
            WorkspaceOwnershipTransferPasswordStatus.Verified,
            result);
    }
}

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferProtectedResponseService(
    WorkspaceOwnershipTransferPasswordService passwords,
    WorkspaceOwnershipTransferResponseService responses)
{
    public async Task<WorkspaceOwnershipTransferProtectedResponseResult>
        AcceptAsync(
            Guid transferId,
            string? recipientId,
            string? password,
            Guid sessionId,
            CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (transferId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation
                .IsValidUserId(recipientId))
        {
            return new(
                WorkspaceOwnershipTransferPasswordStatus.InvalidRequest);
        }

        var confirmation = await passwords.VerifyAsync(
            recipientId, password, ct);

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

        var result = await responses.RespondAsync(
            transferId,
            recipientId,
            true,
            ct,
            expectedSecurityStamp: confirmation.SecurityStamp,
            sessionId: sessionId);

        return new(
            WorkspaceOwnershipTransferPasswordStatus.Verified,
            result);
    }

    public Task<WorkspaceOwnershipTransferResponseResult>
        DeclineAsync(
            Guid transferId,
            string? recipientId,
            Guid sessionId,
            CancellationToken ct = default)
    {
        return responses.RespondAsync(
            transferId, recipientId, false, ct, null, sessionId);
    }
}

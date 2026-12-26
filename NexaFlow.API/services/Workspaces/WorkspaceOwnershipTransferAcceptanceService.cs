using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceOwnershipTransferAcceptanceService(
    WorkspaceOwnershipTransferRoleService roles,
    WorkspaceOwnershipTransferInvitationService invitations)
{
    public async Task<bool> ApplyAsync(
        WorkspaceOwnershipTransfer transfer,
        DateTime now,
        CancellationToken ct)
    {
        if (!await roles.TransferAsync(
                transfer.WorkspaceId,
                transfer.RequestedByUserId,
                transfer.RecipientUserId,
                ct))
        {
            return false;
        }

        await invitations.RevokeAsync(
            transfer.WorkspaceId,
            transfer.RequestedByUserId,
            now, ct);

        return true;
    }
}

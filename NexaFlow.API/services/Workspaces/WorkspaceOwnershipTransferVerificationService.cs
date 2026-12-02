using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferVerificationService(
    AppDbContext db,
    WorkspaceOwnershipTransferEligibilityService eligibility,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceOwnershipTransfer?> VerifyAsync(
        Guid transferId,
        string? recipientId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (transferId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation
                .IsValidUserId(recipientId))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var transfer = await db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == transferId &&
                item.RecipientUserId == recipientId &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.CancelledAt == null &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now,
                ct);

        if (transfer is null)
        {
            return null;
        }

        return await eligibility.IsEligibleAsync(
            transfer.WorkspaceId,
            transfer.RequestedByUserId,
            transfer.RecipientUserId,
            ct)
                ? transfer
                : null;
    }
}

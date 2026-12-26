using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferConsumptionService(
    AppDbContext db)
{
    public async Task<bool> ConsumeAsync(
        WorkspaceOwnershipTransfer transfer,
        bool accept,
        DateTime now,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Transfer consumption requires a transaction.");
        }

        var stamp = Guid.NewGuid();

        var affected = await db.WorkspaceOwnershipTransfers
            .Where(item =>
                item.Id == transfer.Id &&
                item.WorkspaceId == transfer.WorkspaceId &&
                item.RequestedByUserId ==
                    transfer.RequestedByUserId &&
                item.RecipientUserId ==
                    transfer.RecipientUserId &&
                item.ConcurrencyStamp ==
                    transfer.ConcurrencyStamp &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.CancelledAt == null &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.AcceptedAt,
                    accept ? (DateTime?)now : null)
                .SetProperty(
                    item => item.DeclinedAt,
                    accept ? null : (DateTime?)now)
                .SetProperty(
                    item => item.ConcurrencyStamp,
                    stamp),
                ct);

        return affected == 1;
    }
}

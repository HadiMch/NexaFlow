using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceOwnershipTransferMembershipInvalidationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<int> CancelForRemovedMemberAsync(
        Guid workspaceId,
        string userId,
        string actorUserId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Transfer invalidation requires a transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var query = db.WorkspaceOwnershipTransfers
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                item.RecipientUserId == userId &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.CancelledAt == null);

        var pending = await query
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        if (pending is null)
        {
            return 0;
        }

        var cancelledAt = now < pending.CreatedAt
            ? pending.CreatedAt : now;

        var affected = await query
            .Where(item =>
                item.Id == pending.Id &&
                item.ConcurrencyStamp == pending.ConcurrencyStamp)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.CancelledAt,
                    (DateTime?)cancelledAt)
                .SetProperty(
                    item => item.ConcurrencyStamp,
                    stamp),
                ct);

        if (affected != 1)
        {
            throw new DbUpdateConcurrencyException(
                "Pending ownership transfer was modified.");
        }

        new WorkspaceOwnershipTransferAuditWriter(db).Add(
            workspaceId,
            pending.Id,
            actorUserId,
            WorkspaceOwnershipTransferAuditType.RecipientRemoved,
            null,
            cancelledAt);

        await db.SaveChangesAsync(ct);

        return affected;
    }
}

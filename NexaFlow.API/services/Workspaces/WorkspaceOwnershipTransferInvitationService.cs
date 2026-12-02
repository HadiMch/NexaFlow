using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferInvitationService(
    AppDbContext db,
    WorkspaceInvitationDeliveryCancellationService deliveries)
{
    public async Task RevokeAsync(
        Guid workspaceId,
        string formerOwnerId,
        DateTime now,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Invitation invalidation requires a transaction.");
        }

        var pending = db.WorkspaceInvitations
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                item.InvitedByUserId == formerOwnerId &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null);

        var ids = await pending
            .Select(item => item.Id)
            .ToListAsync(ct);

        if (ids.Count == 0)
        {
            return;
        }

        var stamp = Guid.NewGuid();

        var affected = await pending.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(
                    item => item.RevokedAt,
                    item => (DateTime?)(
                        now >= item.CreatedAt
                            ? now
                            : item.CreatedAt))
                .SetProperty(
                    item => item.ConcurrencyStamp,
                    stamp),
            ct);

        if (affected != ids.Count)
        {
            throw new DbUpdateConcurrencyException(
                "Outstanding invitations changed during transfer.");
        }

        foreach (var id in ids)
        {
            await deliveries.CancelAsync(id, now, ct);
        }
    }
}

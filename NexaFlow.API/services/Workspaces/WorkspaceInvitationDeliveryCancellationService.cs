using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryCancellationService(
    AppDbContext db)
{
    public Task<int> CancelAsync(
        Guid invitationId,
        DateTime now,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Delivery cancellation requires a transaction.");
        }

        var stamp = Guid.NewGuid();

        return db.WorkspaceInvitationDeliveries
            .Where(item =>
                item.InvitationId == invitationId &&
                (item.Status ==
                    WorkspaceInvitationDeliveryStatus.Pending ||
                 item.Status ==
                    WorkspaceInvitationDeliveryStatus.Processing))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        WorkspaceInvitationDeliveryStatus.Cancelled)
                    .SetProperty(
                        item => item.CancelledAt,
                        item => (DateTime?)(
                            now >= item.CreatedAt
                                ? now
                                : item.CreatedAt))
                    .SetProperty(
                        item => item.ProtectedToken,
                        (string?)null)
                    .SetProperty(
                        item => item.LeaseId,
                        (Guid?)null)
                    .SetProperty(
                        item => item.LeaseExpiresAt,
                        (DateTime?)null)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        stamp),
                ct);
    }
}

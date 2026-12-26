using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryLeaseService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public IQueryable<WorkspaceInvitationDelivery> OwnedLease(
        Guid deliveryId,
        Guid leaseId)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return db.WorkspaceInvitationDeliveries
            .Where(item =>
                deliveryId != Guid.Empty &&
                leaseId != Guid.Empty &&
                item.Id == deliveryId &&
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Processing &&
                item.LeaseId == leaseId &&
                item.LeaseExpiresAt > now);
    }

    public Task<bool> IsOwnedAsync(
        Guid deliveryId,
        Guid leaseId,
        CancellationToken ct = default)
    {
        return OwnedLease(deliveryId, leaseId)
            .AnyAsync(ct);
    }
}

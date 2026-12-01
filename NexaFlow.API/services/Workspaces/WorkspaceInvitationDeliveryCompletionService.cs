using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryCompletionService(
    WorkspaceInvitationDeliveryLeaseService leases,
    TimeProvider timeProvider)
{
    public async Task<bool> CompleteAsync(
        Guid deliveryId,
        Guid leaseId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var affected = await leases
            .OwnedLease(deliveryId, leaseId)
            .Where(item => item.LastAttemptAt <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        WorkspaceInvitationDeliveryStatus.Delivered)
                    .SetProperty(
                        item => item.DeliveredAt,
                        (DateTime?)now)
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

        return affected == 1;
    }
}

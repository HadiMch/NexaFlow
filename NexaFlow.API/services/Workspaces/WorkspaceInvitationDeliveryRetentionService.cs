using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryRetentionService(
    AppDbContext db,
    IOptions<WorkspaceInvitationDeliveryOptions> options,
    TimeProvider timeProvider)
{
    public async Task<int> DeleteExpiredAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var cutoff = timeProvider.GetUtcNow().UtcDateTime
            .AddDays(-options.Value.TerminalRetentionDays);

        var eligible = db.WorkspaceInvitationDeliveries
            .Where(item =>
                item.ProtectedToken == null &&
                item.LeaseId == null &&
                item.LeaseExpiresAt == null &&
                (
                    (item.Status ==
                        WorkspaceInvitationDeliveryStatus.Delivered &&
                     item.DeliveredAt <= cutoff) ||
                    (item.Status ==
                        WorkspaceInvitationDeliveryStatus.Failed &&
                     item.FailedAt <= cutoff) ||
                    (item.Status ==
                        WorkspaceInvitationDeliveryStatus.Cancelled &&
                     item.CancelledAt <= cutoff)
                ));

        var ids = await eligible
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => item.Id)
            .ToListAsync(ct);

        if (ids.Count == 0)
        {
            return 0;
        }

        return await eligible
            .Where(item => ids.Contains(item.Id))
            .ExecuteDeleteAsync(ct);
    }
}

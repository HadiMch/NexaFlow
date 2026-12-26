using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryReconciliationService(
    AppDbContext db,
    IOptions<WorkspaceInvitationDeliveryOptions> options,
    TimeProvider timeProvider)
{
    public async Task<int> ReconcileAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var invalid = db.WorkspaceInvitationDeliveries
            .Where(item =>
                (item.Status ==
                    WorkspaceInvitationDeliveryStatus.Pending ||
                 item.Status ==
                    WorkspaceInvitationDeliveryStatus.Processing) &&
                item.CreatedAt <= now &&
                (item.Invitation.AcceptedAt != null ||
                 item.Invitation.DeclinedAt != null ||
                 item.Invitation.RevokedAt != null ||
                 item.Invitation.ExpiresAt <= now));

        var ids = await invalid
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => item.Id)
            .ToListAsync(ct);

        var stamp = Guid.NewGuid();

        var cancelled = await invalid
            .Where(item => ids.Contains(item.Id))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        WorkspaceInvitationDeliveryStatus.Cancelled)
                    .SetProperty(
                        item => item.CancelledAt,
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

        var exhausted = db.WorkspaceInvitationDeliveries
            .Where(item =>
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Pending &&
                item.AttemptCount >= options.Value.MaxAttempts &&
                item.CreatedAt <= now &&
                item.Invitation.AcceptedAt == null &&
                item.Invitation.DeclinedAt == null &&
                item.Invitation.RevokedAt == null &&
                item.Invitation.ExpiresAt > now);

        var exhaustedIds = await exhausted
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => item.Id)
            .ToListAsync(ct);

        var failedStamp = Guid.NewGuid();

        var failed = await exhausted
            .Where(item => exhaustedIds.Contains(item.Id))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.Status,
                        WorkspaceInvitationDeliveryStatus.Failed)
                    .SetProperty(
                        item => item.FailedAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.ProtectedToken,
                        (string?)null)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        failedStamp),
                ct);

        return cancelled + failed;
    }
}

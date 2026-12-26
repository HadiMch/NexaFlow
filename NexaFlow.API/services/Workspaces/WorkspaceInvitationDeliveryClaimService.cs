using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryClaimService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<WorkspaceInvitationDeliveryOptions> options)
{
    public async Task<WorkspaceInvitationDeliveryClaim?>
        ClaimNextAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Invitation claiming requires an independent operation.");
        }

        var settings = options.Value;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var candidate = await db.WorkspaceInvitationDeliveries
                .AsNoTracking()
                .Where(item =>
                    item.Status ==
                        WorkspaceInvitationDeliveryStatus.Pending &&
                    item.NextAttemptAt <= now &&
                    item.AttemptCount < settings.MaxAttempts &&
                    item.ProtectedToken != null &&
                    item.Invitation.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active &&
                    item.Invitation.AcceptedAt == null &&
                    item.Invitation.DeclinedAt == null &&
                    item.Invitation.RevokedAt == null &&
                    item.Invitation.ExpiresAt > now)
                .OrderBy(item => item.NextAttemptAt)
                .ThenBy(item => item.CreatedAt)
                .ThenBy(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.InvitationId,
                    item.ConcurrencyStamp,
                    item.AttemptCount
                })
                .FirstOrDefaultAsync(ct);

            if (candidate is null)
            {
                return null;
            }

            var claimTime =
                timeProvider.GetUtcNow().UtcDateTime;

            var leaseId = Guid.NewGuid();
            var stamp = Guid.NewGuid();

            var leaseExpiresAt = claimTime.AddSeconds(
                settings.LeaseDurationSeconds);

            var affected = await db.WorkspaceInvitationDeliveries
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp &&
                    item.Status ==
                        WorkspaceInvitationDeliveryStatus.Pending &&
                    item.NextAttemptAt <= claimTime &&
                    item.AttemptCount < settings.MaxAttempts &&
                    item.ProtectedToken != null &&
                    item.Invitation.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active &&
                    item.Invitation.AcceptedAt == null &&
                    item.Invitation.DeclinedAt == null &&
                    item.Invitation.RevokedAt == null &&
                    item.Invitation.ExpiresAt > claimTime)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.Status,
                            WorkspaceInvitationDeliveryStatus.Processing)
                        .SetProperty(
                            item => item.LeaseId,
                            (Guid?)leaseId)
                        .SetProperty(
                            item => item.LeaseExpiresAt,
                            (DateTime?)leaseExpiresAt)
                        .SetProperty(
                            item => item.LastAttemptAt,
                            (DateTime?)claimTime)
                        .SetProperty(
                            item => item.AttemptCount,
                            item => item.AttemptCount + 1)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            stamp),
                    ct);

            if (affected == 0)
            {
                continue;
            }

            return new WorkspaceInvitationDeliveryClaim(
                candidate.Id,
                candidate.InvitationId,
                leaseId,
                candidate.AttemptCount + 1,
                leaseExpiresAt);
        }
    }
}

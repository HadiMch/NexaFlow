using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryRecoveryService(
    AppDbContext db,
    WorkspaceInvitationRetryDelayCalculator delays,
    IOptions<WorkspaceInvitationDeliveryOptions> options,
    TimeProvider timeProvider)
{
    public async Task<int> RecoverAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Delivery recovery requires an independent operation.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidates = await db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .Where(item =>
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Processing &&
                item.LeaseExpiresAt <= now)
            .OrderBy(item => item.LeaseExpiresAt)
            .ThenBy(item => item.Id)
            .Take(options.Value.BatchSize)
            .Select(item => new
            {
                item.Id,
                item.LeaseId,
                item.ConcurrencyStamp,
                item.AttemptCount,
                item.Invitation.ExpiresAt,
                item.Invitation.AcceptedAt,
                item.Invitation.DeclinedAt,
                item.Invitation.RevokedAt
            })
            .ToListAsync(ct);

        var recovered = 0;

        foreach (var candidate in candidates)
        {
            ct.ThrowIfCancellationRequested();

            var next = now.Add(
                delays.Calculate(candidate.AttemptCount));

            var cancelled =
                candidate.AcceptedAt is not null ||
                candidate.DeclinedAt is not null ||
                candidate.RevokedAt is not null ||
                candidate.ExpiresAt <= now;

            var terminal =
                candidate.AttemptCount >= options.Value.MaxAttempts ||
                next >= candidate.ExpiresAt;

            var status = cancelled
                ? WorkspaceInvitationDeliveryStatus.Cancelled
                : terminal
                    ? WorkspaceInvitationDeliveryStatus.Failed
                    : WorkspaceInvitationDeliveryStatus.Pending;

            var stamp = Guid.NewGuid();

            recovered += await db.WorkspaceInvitationDeliveries
                .Where(item =>
                    item.Id == candidate.Id &&
                    item.Status ==
                        WorkspaceInvitationDeliveryStatus.Processing &&
                    item.LeaseId == candidate.LeaseId &&
                    item.LeaseExpiresAt <= now &&
                    item.ConcurrencyStamp ==
                        candidate.ConcurrencyStamp &&
                    item.Invitation.AcceptedAt ==
                        candidate.AcceptedAt &&
                    item.Invitation.DeclinedAt ==
                        candidate.DeclinedAt &&
                    item.Invitation.RevokedAt ==
                        candidate.RevokedAt &&
                    item.Invitation.ExpiresAt ==
                        candidate.ExpiresAt)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Status, status)
                        .SetProperty(
                            item => item.NextAttemptAt,
                            item => status ==
                                WorkspaceInvitationDeliveryStatus.Pending
                                    ? next
                                    : item.NextAttemptAt)
                        .SetProperty(
                            item => item.ProtectedToken,
                            item => status ==
                                WorkspaceInvitationDeliveryStatus.Pending
                                    ? item.ProtectedToken
                                    : null)
                        .SetProperty(
                            item => item.FailedAt,
                            status ==
                                WorkspaceInvitationDeliveryStatus.Failed
                                    ? (DateTime?)now
                                    : null)
                        .SetProperty(
                            item => item.CancelledAt,
                            status ==
                                WorkspaceInvitationDeliveryStatus.Cancelled
                                    ? (DateTime?)now
                                    : null)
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

        return recovered;
    }
}

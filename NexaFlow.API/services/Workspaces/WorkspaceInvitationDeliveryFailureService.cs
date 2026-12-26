using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryFailureService(
    WorkspaceInvitationDeliveryLeaseService leases,
    WorkspaceInvitationRetryDelayCalculator delays,
    IOptions<WorkspaceInvitationDeliveryOptions> options,
    TimeProvider timeProvider)
{
    public async Task<bool> FailAsync(
        Guid deliveryId,
        Guid leaseId,
        bool permanent,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var current = await leases
            .OwnedLease(deliveryId, leaseId)
            .AsNoTracking()
            .Select(item => new
            {
                item.AttemptCount,
                item.ConcurrencyStamp,
                item.Invitation.ExpiresAt,
                item.Invitation.AcceptedAt,
                item.Invitation.DeclinedAt,
                item.Invitation.RevokedAt
            })
            .SingleOrDefaultAsync(ct);

        if (current is null)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var next = now.Add(
            delays.Calculate(current.AttemptCount));

        var cancelled =
            current.AcceptedAt is not null ||
            current.DeclinedAt is not null ||
            current.RevokedAt is not null ||
            current.ExpiresAt <= now;

        var terminal =
            permanent ||
            current.AttemptCount >= options.Value.MaxAttempts ||
            next >= current.ExpiresAt;

        var status = cancelled
            ? WorkspaceInvitationDeliveryStatus.Cancelled
            : terminal
                ? WorkspaceInvitationDeliveryStatus.Failed
                : WorkspaceInvitationDeliveryStatus.Pending;

        var stamp = Guid.NewGuid();

        var affected = await leases
            .OwnedLease(deliveryId, leaseId)
            .Where(item =>
                item.ConcurrencyStamp == current.ConcurrencyStamp &&
                item.Invitation.AcceptedAt == current.AcceptedAt &&
                item.Invitation.DeclinedAt == current.DeclinedAt &&
                item.Invitation.RevokedAt == current.RevokedAt &&
                item.Invitation.ExpiresAt == current.ExpiresAt &&
                item.LastAttemptAt <= now)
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
                        item => item.FailedAt,
                        status == WorkspaceInvitationDeliveryStatus.Failed
                            ? (DateTime?)now
                            : null)
                    .SetProperty(
                        item => item.CancelledAt,
                        status == WorkspaceInvitationDeliveryStatus.Cancelled
                            ? (DateTime?)now
                            : null)
                    .SetProperty(
                        item => item.ProtectedToken,
                        item => status ==
                            WorkspaceInvitationDeliveryStatus.Pending
                                ? item.ProtectedToken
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

        return affected == 1;
    }
}

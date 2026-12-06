using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryEligibilityService(
    AppDbContext db,
    WorkspaceInvitationDeliveryLeaseService leases,
    TimeProvider timeProvider)
{
    internal IQueryable<WorkspaceInvitationDelivery> EligibleLease(
        Guid deliveryId,
        Guid leaseId)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return leases.OwnedLease(deliveryId, leaseId)
            .Where(item =>
                item.ProtectedToken != null &&
                item.Invitation.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active &&
                item.Invitation.CreatedAt <= now &&
                item.Invitation.ExpiresAt > now &&
                item.Invitation.AcceptedAt == null &&
                item.Invitation.DeclinedAt == null &&
                item.Invitation.RevokedAt == null &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId ==
                        item.Invitation.WorkspaceId &&
                    member.UserId ==
                        item.Invitation.InvitedByUserId &&
                    member.Role == WorkspaceRole.Owner &&
                    member.User.IsActive));
    }

    public Task<bool> IsEligibleAsync(
        Guid deliveryId,
        Guid leaseId,
        CancellationToken ct = default)
    {
        return EligibleLease(deliveryId, leaseId)
            .AnyAsync(ct);
    }
}

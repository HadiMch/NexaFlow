using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationReadService(
    AppDbContext db,
    WorkspaceInvitationEligibilityService eligibility,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<WorkspaceInvitationResponseDto>?>
        GetAsync(
            Guid workspaceId,
            string? ownerId,
            int limit = 100,
            CancellationToken ct = default,
            int offset = 0)
    {
        ct.ThrowIfCancellationRequested();

        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(ownerId) ||
            ownerId.Length > 450 ||
            ownerId.Any(char.IsControl) ||
            limit < 1 ||
            limit > 100 ||
            offset < 0 ||
            offset > 100000)
        {
            return null;
        }

        if (!await eligibility.IsAuthorizedAsync(
                workspaceId, ownerId, ct))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await db.WorkspaceInvitations
            .AsNoTracking()
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == workspaceId &&
                    member.UserId == ownerId &&
                    member.Role == WorkspaceRole.Owner &&
                    member.User.IsActive &&
                    member.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active))
            .OrderByDescending(item =>
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null &&
                item.ExpiresAt > now)
            .ThenByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Skip(offset)
            .Take(limit)
            .Select(item => new WorkspaceInvitationResponseDto(
                item.Id,
                item.RecipientEmail,
                item.CreatedAt,
                item.ExpiresAt,
                item.AcceptedAt != null
                    ? "Accepted"
                    : item.DeclinedAt != null
                        ? "Declined"
                        : item.RevokedAt != null
                            ? "Revoked"
                            : item.ExpiresAt <= now
                                ? "Expired"
                                : "Pending",
                db.WorkspaceInvitationDeliveries
                    .Where(delivery => delivery.InvitationId == item.Id)
                    .OrderByDescending(delivery => delivery.CreatedAt)
                    .ThenByDescending(delivery => delivery.Id)
                    .Select(delivery => delivery.Status.ToString())
                    .FirstOrDefault(),
                db.WorkspaceInvitationDeliveries
                    .Where(delivery => delivery.InvitationId == item.Id)
                    .OrderByDescending(delivery => delivery.CreatedAt)
                    .ThenByDescending(delivery => delivery.Id)
                    .Select(delivery => delivery.DeliveredAt)
                    .FirstOrDefault()))
            .ToListAsync(ct);
    }
}

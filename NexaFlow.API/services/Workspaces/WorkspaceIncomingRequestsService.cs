using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceIncomingRequest(
    Guid Id,
    Guid WorkspaceId,
    string WorkspaceName,
    string Type,
    DateTime CreatedAt,
    DateTime ExpiresAt);

public sealed class WorkspaceIncomingRequestsService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<WorkspaceIncomingRequest>> ListAsync(
        string userId,
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var account = await db.Users
            .AsNoTracking()
            .Where(user =>
                user.Id == userId &&
                user.IsActive &&
                user.EmailConfirmed)
            .Select(user => new { user.Id, user.NormalizedEmail })
            .SingleOrDefaultAsync(ct);

        if (account is null)
        {
            return [];
        }

        var transfers = await db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .Where(item =>
                item.RecipientUserId == userId &&
                db.Users.Any(user =>
                    user.Id == userId &&
                    user.IsActive &&
                    user.EmailConfirmed) &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.CancelledAt == null &&
                item.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == userId &&
                    member.User.IsActive &&
                    (member.Role == WorkspaceRole.Member ||
                     member.Role == WorkspaceRole.Admin)) &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == item.RequestedByUserId &&
                    member.User.IsActive &&
                    member.Role == WorkspaceRole.Owner) &&
                db.WorkspaceMemberships.Count(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.Role == WorkspaceRole.Owner) == 1)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(50)
            .Select(item => new WorkspaceIncomingRequest(
                item.Id,
                item.WorkspaceId,
                item.Workspace.Name,
                "OwnershipTransfer",
                item.CreatedAt,
                item.ExpiresAt))
            .ToListAsync(ct);

        var invitations = await db.WorkspaceInvitations
            .AsNoTracking()
            .Where(item =>
                db.Users.Any(user =>
                    user.Id == userId &&
                    user.IsActive &&
                    user.EmailConfirmed &&
                    user.NormalizedEmail != null &&
                    user.NormalizedEmail == item.NormalizedRecipientEmail) &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null &&
                item.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == item.InvitedByUserId &&
                    member.User.IsActive &&
                    member.Role == WorkspaceRole.Owner) &&
                !db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == userId))
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(50)
            .Select(item => new WorkspaceIncomingRequest(
                item.Id,
                item.WorkspaceId,
                item.Workspace.Name,
                "Invitation",
                item.CreatedAt,
                item.ExpiresAt))
            .ToListAsync(ct);

        return transfers.Concat(invitations)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(50)
            .ToList();
    }
}
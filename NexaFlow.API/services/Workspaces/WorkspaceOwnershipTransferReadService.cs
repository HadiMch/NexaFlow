using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferReadService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceOwnershipTransferDto?> GetAsync(
        Guid workspaceId,
        string? userId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (workspaceId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation.IsValidUserId(userId))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                item.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.CancelledAt == null)
            .Where(item =>
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == userId &&
                    member.User.IsActive &&
                    member.Role == WorkspaceRole.Owner)
                ||
                (
                    item.RecipientUserId == userId &&
                    item.CreatedAt <= now &&
                    item.ExpiresAt > now &&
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
                        member.Role == WorkspaceRole.Owner) == 1
                ))
            .Select(item => new WorkspaceOwnershipTransferDto(
                item.Id,
                item.WorkspaceId,
                item.Workspace.Name,
                item.RequestedByUserId,
                item.RecipientUserId,
                item.CreatedAt,
                item.ExpiresAt,
                item.ExpiresAt <= now,
                db.Users
                    .Where(user => user.Id == item.RecipientUserId)
                    .Select(user => user.Email)
                    .FirstOrDefault()))
            .SingleOrDefaultAsync(ct);
    }
}

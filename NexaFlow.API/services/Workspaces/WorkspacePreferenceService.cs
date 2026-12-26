using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspacePreferenceService(AppDbContext db)
{
    public async Task<bool> SaveAsync(
        string userId,
        Guid workspaceId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            workspaceId == Guid.Empty)
        {
            return false;
        }

        var updated = await db.Users
            .Where(user =>
                user.Id == userId &&
                user.IsActive &&
                db.WorkspaceMemberships.Any(member =>
                    member.UserId == user.Id &&
                    member.WorkspaceId == workspaceId &&
                    member.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active &&
                    (member.Role == WorkspaceRole.Owner ||
                     member.Role == WorkspaceRole.Admin ||
                     member.Role == WorkspaceRole.Member)))
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    user => user.PreferredWorkspaceId,
                    (Guid?)workspaceId), ct);

        return updated == 1;
    }
}
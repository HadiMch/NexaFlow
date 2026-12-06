using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationEligibilityService(
    AppDbContext db)
{
    public Task<bool> IsAuthorizedAsync(
        Guid workspaceId,
        string ownerId,
        CancellationToken ct)
    {
        return db.WorkspaceMemberships
            .AsNoTracking()
            .AnyAsync(member =>
                member.WorkspaceId == workspaceId &&
                member.UserId == ownerId &&
                member.Role == WorkspaceRole.Owner &&
                member.User.IsActive &&
                    member.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active,
                ct);
    }

    public Task<bool> IsExistingMemberAsync(
        Guid workspaceId,
        string normalizedEmail,
        CancellationToken ct)
    {
        return db.WorkspaceMemberships
            .AsNoTracking()
            .AnyAsync(member =>
                member.WorkspaceId == workspaceId &&
                member.User.NormalizedEmail == normalizedEmail,
                ct);
    }
}

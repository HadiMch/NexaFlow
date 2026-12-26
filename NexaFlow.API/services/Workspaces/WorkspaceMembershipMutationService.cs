using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceMembershipMutationService(
    AppDbContext db)
{
    internal async Task<WorkspaceMemberResponseDto?>
        UpdateRoleCoreAsync(
            Guid workspaceId,
            string actorUserId,
            string targetUserId,
            WorkspaceRole newRole,
            CancellationToken ct)
    {
        // This service only permits Member and Admin roles.
        if (newRole is not
            (WorkspaceRole.Member or WorkspaceRole.Admin))
        {
            return null;
        }

        // No self-modification.
        if (actorUserId == targetUserId)
        {
            return null;
        }

        // Authorization is repeated within the SQL update.
        // The actor must be an active workspace Owner.
        var updated = await db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == targetUserId &&
                (m.Role == WorkspaceRole.Member ||
                 m.Role == WorkspaceRole.Admin) &&
                db.WorkspaceMemberships.Any(actor =>
                    actor.WorkspaceId == workspaceId &&
                    actor.UserId == actorUserId &&
                    actor.Role == WorkspaceRole.Owner &&
                    actor.User.IsActive &&
                    actor.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    m => m.Role, newRole),
                ct);

        if (updated == 0)
        {
            return null;
        }

        var member = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == targetUserId)
            .Select(m => new
            {
                m.UserId,
                m.User.Email,
                m.Role,
                m.CreatedAt
            })
            .SingleOrDefaultAsync(ct);

        if (member is null)
        {
            return null;
        }

        return new WorkspaceMemberResponseDto
        {
            UserId = member.UserId,
            Email = member.Email ?? string.Empty,
            Role = member.Role.ToString(),
            JoinedAt = member.CreatedAt
        };
    }

}

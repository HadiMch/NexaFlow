
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceMembershipService(
    AppDbContext db)
{
    public async Task<IReadOnlyList<WorkspaceMemberResponseDto>>
        GetMembersAsync(
            Guid workspaceId,
            CancellationToken ct)
    {
        var members = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId)
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.User.Email)
            .Select(m => new
            {
                m.UserId,
                m.User.Email,
                m.Role,
                m.CreatedAt
            })
            .ToListAsync(ct);

        return members.Select(m => new WorkspaceMemberResponseDto
        {
            UserId = m.UserId,
            Email = m.Email ?? string.Empty,
            Role = m.Role.ToString(),
            JoinedAt = m.CreatedAt
        }).ToList();
    }

    public async Task<WorkspaceMemberResponseDto?>
        UpdateRoleAsync(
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
                    actor.User.IsActive))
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

    public async Task<bool> RemoveMemberAsync(
        Guid workspaceId,
        string actorUserId,
        string targetUserId,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(actorUserId) ||
            string.IsNullOrWhiteSpace(targetUserId) ||
            actorUserId == targetUserId)
        {
            return false;
        }

        // Authorization is rechecked within the DELETE statement.
        // Only an active Owner may remove a Member or Admin.
        var deleted = await db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == targetUserId &&
                (m.Role == WorkspaceRole.Member ||
                 m.Role == WorkspaceRole.Admin) &&
                db.WorkspaceMemberships.Any(actor =>
                    actor.WorkspaceId == workspaceId &&
                    actor.UserId == actorUserId &&
                    actor.Role == WorkspaceRole.Owner &&
                    actor.User.IsActive))
            .ExecuteDeleteAsync(ct);

        return deleted == 1;
    }
}

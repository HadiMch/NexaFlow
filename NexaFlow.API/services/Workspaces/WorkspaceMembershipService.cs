
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceMembershipService(
    AppDbContext db,
    TimeProvider timeProvider)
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

    public Task<WorkspaceMemberResponseDto?> UpdateRoleAsync(
        Guid workspaceId,
        string actorUserId,
        string targetUserId,
        WorkspaceRole newRole,
        CancellationToken ct)
    {
        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, actorUserId, targetUserId) ||
            newRole is not (WorkspaceRole.Member or WorkspaceRole.Admin))
        {
            return Task.FromResult<WorkspaceMemberResponseDto?>(null);
        }

        return new WorkspaceMembershipMutationTransaction(db)
            .ExecuteAsync<WorkspaceMemberResponseDto?>(
                workspaceId,
                actorUserId,
                () => new WorkspaceMembershipMutationService(db).UpdateRoleCoreAsync(
                    workspaceId, actorUserId,
                    targetUserId, newRole, ct),
                null,
                ct);
    }

    public async Task<bool> RemoveMemberAsync(
        Guid workspaceId,
        string actorUserId,
        string targetUserId,
        CancellationToken ct)
    {
        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, actorUserId, targetUserId))
        {
            return false;
        }

        var expectedRole = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member =>
                member.WorkspaceId == workspaceId &&
                member.UserId == actorUserId &&
                member.User.IsActive &&
                member.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Select(member => (WorkspaceRole?)member.Role)
            .SingleOrDefaultAsync(ct);

        if (expectedRole is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return false;
        }

        return await new WorkspaceMembershipMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                actorUserId,
                () => new WorkspaceMembershipRemovalService(db, timeProvider).RemoveMemberCoreAsync(
                    workspaceId, actorUserId, targetUserId, expectedRole.Value, ct),
                false,
                ct);
    }


    public Task<bool> LeaveWorkspaceAsync(
        Guid workspaceId,
        string actorUserId,
        CancellationToken ct)
    {
        if (workspaceId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation.IsValidUserId(actorUserId))
        {
            return Task.FromResult(false);
        }

        return new WorkspaceMembershipMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                actorUserId,
                async () =>
                {
                    var deleted = await db.WorkspaceMemberships
                        .Where(member =>
                            member.WorkspaceId == workspaceId &&
                            member.UserId == actorUserId &&
                            member.User.IsActive &&
                            member.Workspace.LifecycleStatus ==
                                WorkspaceLifecycleStatus.Active &&
                            (member.Role == WorkspaceRole.Member ||
                             member.Role == WorkspaceRole.Admin))
                        .ExecuteDeleteAsync(ct);

                    if (deleted != 1)
                    {
                        return false;
                    }

                    await new WorkspaceOwnershipTransferMembershipInvalidationService(
                            db, timeProvider)
                        .CancelForRemovedMemberAsync(
                            workspaceId, actorUserId, actorUserId, ct);

                    return true;
                },
                false,
                ct);
    }
}

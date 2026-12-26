using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceMembershipRemovalService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    internal async Task<bool> RemoveMemberCoreAsync(
        Guid workspaceId,
        string actorUserId,
        string targetUserId,
        WorkspaceRole expectedRole,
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
        // Owners may remove Members or Admins; Admins may remove Members.
        var deleted = await db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == targetUserId &&
                (m.Role == WorkspaceRole.Member ||
                 m.Role == WorkspaceRole.Admin) &&
                db.WorkspaceMemberships.Any(actor =>
                    actor.WorkspaceId == workspaceId &&
                    actor.UserId == actorUserId &&
                    actor.Role == expectedRole &&
                    (actor.Role == WorkspaceRole.Owner ||
                     (actor.Role == WorkspaceRole.Admin &&
                      m.Role == WorkspaceRole.Member)) &&
                    actor.User.IsActive &&
                    actor.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active))
            .ExecuteDeleteAsync(ct);

        if (deleted != 1)
        {
            return false;
        }

        await new WorkspaceOwnershipTransferMembershipInvalidationService(
                db, timeProvider)
            .CancelForRemovedMemberAsync(
                workspaceId, targetUserId, actorUserId, ct);

        return true;
    }
}

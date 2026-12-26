using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferEligibilityService(
    AppDbContext db)
{
    public async Task<bool> IsEligibleAsync(
        Guid workspaceId,
        string? ownerId,
        string? recipientId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, ownerId, recipientId))
        {
            return false;
        }

        var memberships = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member =>
                member.WorkspaceId == workspaceId &&
                member.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Select(member => new
            {
                member.UserId,
                member.Role,
                member.User.IsActive
            })
            .Where(member =>
                member.Role == WorkspaceRole.Owner ||
                member.UserId == recipientId)
            .ToListAsync(ct);

        var owners = memberships
            .Where(member => member.Role == WorkspaceRole.Owner)
            .ToList();

        if (owners.Count != 1 ||
            owners[0].UserId != ownerId ||
            !owners[0].IsActive)
        {
            return false;
        }

        return memberships.Any(member =>
            member.UserId == recipientId &&
            member.IsActive &&
            (member.Role == WorkspaceRole.Member ||
             member.Role == WorkspaceRole.Admin));
    }
}

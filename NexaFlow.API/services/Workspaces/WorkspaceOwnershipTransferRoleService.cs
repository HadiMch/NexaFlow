using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferRoleService(
    AppDbContext db)
{
    public async Task<bool> TransferAsync(
        Guid workspaceId,
        string ownerId,
        string recipientId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Ownership transition requires a transaction.");
        }

        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, ownerId, recipientId))
        {
            return false;
        }

        var demoted = await db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspaceId &&
                member.UserId == ownerId &&
                member.Role == WorkspaceRole.Owner &&
                member.User.IsActive)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    member => member.Role,
                    WorkspaceRole.Admin),
                ct);

        if (demoted != 1)
        {
            return false;
        }

        var promoted = await db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspaceId &&
                member.UserId == recipientId &&
                member.User.IsActive &&
                (member.Role == WorkspaceRole.Member ||
                 member.Role == WorkspaceRole.Admin))
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    member => member.Role,
                    WorkspaceRole.Owner),
                ct);

        if (promoted != 1)
        {
            throw new DbUpdateConcurrencyException(
                "Ownership recipient is no longer eligible.");
        }

        return true;
    }
}

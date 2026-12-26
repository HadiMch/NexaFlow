using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountDeactivationOwnershipGuard(
    AppDbContext db)
{
    public async Task<bool> HasOwnedWorkspacesAsync(
        string userId,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Account deactivation ownership verification " +
                "requires an active transaction.");
        }

        return await db.WorkspaceMemberships
            .AnyAsync(
                membership =>
                    membership.UserId == userId &&
                    membership.Role == WorkspaceRole.Owner,
                ct);
    }
}

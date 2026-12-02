using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferSecurityGuard(
    AppDbContext db)
{
    public Task<bool> IsCurrentAsync(
        string userId,
        string? expectedSecurityStamp,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Security verification requires a transaction.");
        }

        if (!WorkspaceOwnershipTransferValidation.IsValidUserId(userId) ||
            string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return Task.FromResult(false);
        }

        return db.Users
            .AsNoTracking()
            .AnyAsync(user =>
                user.Id == userId &&
                user.IsActive &&
                user.EmailConfirmed &&
                user.SecurityStamp == expectedSecurityStamp,
                ct);
    }
}

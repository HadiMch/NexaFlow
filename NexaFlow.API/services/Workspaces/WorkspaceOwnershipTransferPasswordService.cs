using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferPasswordService(
    AppDbContext db,
    AccountPasswordVerificationService verification)
{
    public async Task<WorkspaceOwnershipTransferPasswordResult>
        VerifyAsync(
            string? userId,
            string? password,
            CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!WorkspaceOwnershipTransferValidation.IsValidUserId(userId) ||
            string.IsNullOrEmpty(password) ||
            password.Length > 256)
        {
            return new(
                WorkspaceOwnershipTransferPasswordStatus.InvalidRequest);
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Password verification requires a clean context.");
        }

        db.ChangeTracker.Clear();

        try
        {
            var user = await db.Users
                .SingleOrDefaultAsync(item =>
                    item.Id == userId &&
                    item.IsActive &&
                    item.EmailConfirmed,
                    ct);

            if (user is null ||
                string.IsNullOrWhiteSpace(user.SecurityStamp))
            {
                return new(
                    WorkspaceOwnershipTransferPasswordStatus.VerificationFailed);
            }

            var stamp = user.SecurityStamp;

            var result = await verification.VerifyAsync(
                user, password);

            ct.ThrowIfCancellationRequested();

            if (result.IsLockedOut)
            {
                return new(
                    WorkspaceOwnershipTransferPasswordStatus.AccountLocked);
            }

            if (!result.Succeeded)
            {
                return new(
                    WorkspaceOwnershipTransferPasswordStatus.VerificationFailed);
            }

            return new(
                WorkspaceOwnershipTransferPasswordStatus.Verified,
                stamp);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}

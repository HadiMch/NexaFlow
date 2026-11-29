using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountPasswordService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    AccountVerificationInvalidationService invalidation,
    AccountSecurityNotificationOutboxWriter outboxWriter)
{
    public async Task<IdentityResult> ChangePasswordAsync(
        ApplicationUser user,
        ChangePasswordDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Password changes require an independent transaction " +
                "and a database context without pending changes.");
        }

        if (!user.IsActive)
        {
            return Failure(
                "InactiveAccount",
                "The account is inactive.");
        }

        if (!HasValidInput(request))
        {
            return Failure(
                "PasswordInvalid",
                "Invalid password input.");
        }

        if (string.Equals(
                request.CurrentPassword,
                request.NewPassword,
                StringComparison.Ordinal))
        {
            return Failure(
                "PasswordUnchanged",
                "The new password must differ from the current password.");
        }

        var expectedSecurityStamp = user.SecurityStamp;

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var committed = false;

        try
        {
            var account = await db.Users.SingleOrDefaultAsync(
                item => item.Id == user.Id,
                cancellationToken);

            if (account is null)
            {
                return Failure(
                    "InactiveAccount",
                    "The account is unavailable.");
            }

            await db.Entry(account).ReloadAsync(cancellationToken);

            if (db.Entry(account).State == EntityState.Detached ||
                !account.IsActive ||
                !account.EmailConfirmed)
            {
                return Failure(
                    "InactiveAccount",
                    "The account is unavailable.");
            }

            if (string.IsNullOrWhiteSpace(expectedSecurityStamp) ||
                !string.Equals(
                    account.SecurityStamp,
                    expectedSecurityStamp,
                    StringComparison.Ordinal))
            {
                return ConcurrencyFailure();
            }

            var result = await userManager.ChangePasswordAsync(
                account,
                request.CurrentPassword,
                request.NewPassword);

            if (!result.Succeeded)
            {
                return result;
            }

            if (string.IsNullOrWhiteSpace(account.SecurityStamp) ||
                string.Equals(
                    account.SecurityStamp,
                    expectedSecurityStamp,
                    StringComparison.Ordinal))
            {
                return Failure(
                    "SecurityStampUpdateFailed",
                    "Unable to complete the password change.");
            }

            await invalidation.InvalidateAsync(
                account.Id,
                cancellationToken,
                AccountSecurityEventType.PasswordChanged);

            cancellationToken.ThrowIfCancellationRequested();

            await outboxWriter.EnqueuePasswordChangedAsync(
                Guid.NewGuid(),
                account.Id,
                account.Email!,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            committed = true;

            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyFailure();
        }
        catch (Exception exception)
            when (PasswordResetDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception))
        {
            return ConcurrencyFailure();
        }
        finally
        {
            if (!committed)
            {
                try
                {
                    await transaction.RollbackAsync(
                        CancellationToken.None);
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            }
        }
    }

    private static bool HasValidInput(ChangePasswordDto request)
    {
        return !string.IsNullOrWhiteSpace(request.CurrentPassword) &&
            request.CurrentPassword.Length <= 256 &&
            !string.IsNullOrWhiteSpace(request.NewPassword) &&
            request.NewPassword.Length >= 14 &&
            request.NewPassword.Length <= 256 &&
            string.Equals(
                request.NewPassword,
                request.ConfirmNewPassword,
                StringComparison.Ordinal);
    }

    private static IdentityResult ConcurrencyFailure()
    {
        return Failure(
            "ConcurrencyFailure",
            "The account was modified.");
    }

    private static IdentityResult Failure(
        string code,
        string description)
    {
        return IdentityResult.Failed(new IdentityError
        {
            Code = code,
            Description = description
        });
    }
}

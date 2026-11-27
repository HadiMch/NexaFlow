using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetIdentityUpdater(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    AccountVerificationTokenService tokenService)
{
    public async Task<PasswordResetConfirmationStatus> UpdateAsync(
        ApplicationUser user,
        string? encodedToken,
        string? newPassword)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Password reset identity updates require " +
                "an active database transaction.");
        }

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.PasswordHash) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp))
        {
            return PasswordResetConfirmationStatus.InvalidVerification;
        }

        if (string.IsNullOrWhiteSpace(newPassword) ||
            newPassword.Length < 14 ||
            newPassword.Length > 256)
        {
            return PasswordResetConfirmationStatus.InvalidPassword;
        }

        if (!tokenService.TryDecodeToken(
                encodedToken,
                out var token))
        {
            return PasswordResetConfirmationStatus.InvalidVerification;
        }

        var tokenValid = await userManager.VerifyUserTokenAsync(
            user,
            userManager.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token);

        if (!tokenValid)
        {
            return PasswordResetConfirmationStatus.InvalidVerification;
        }

        var existingPasswordHash = user.PasswordHash;
        var originalSecurityStamp = user.SecurityStamp;

        var passwordVerification = userManager.PasswordHasher
            .VerifyHashedPassword(
                user,
                existingPasswordHash,
                newPassword);

        if (passwordVerification != PasswordVerificationResult.Failed)
        {
            return PasswordResetConfirmationStatus.PasswordUnchanged;
        }

        var result = await userManager.ResetPasswordAsync(
            user,
            token,
            newPassword);

        if (!result.Succeeded)
        {
            return MapFailure(result);
        }

        var lockoutRecovery =
            new PasswordResetLockoutRecoveryService(
                db,
                userManager);

        var lockoutResult =
            await lockoutRecovery.ClearAsync(user);

        if (!lockoutResult.Succeeded)
        {
            return MapFailure(lockoutResult);
        }

        if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
            string.Equals(
                existingPasswordHash,
                user.PasswordHash,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            string.Equals(
                originalSecurityStamp,
                user.SecurityStamp,
                StringComparison.Ordinal))
        {
            return PasswordResetConfirmationStatus.UpdateFailed;
        }

        return PasswordResetConfirmationStatus.Success;
    }

    private static PasswordResetConfirmationStatus MapFailure(
        IdentityResult result)
    {
        var errors = result.Errors.ToArray();

        if (errors.Any(error => error.Code == "ConcurrencyFailure"))
        {
            return PasswordResetConfirmationStatus.ConcurrentModification;
        }

        if (errors.Any(error => error.Code == "InvalidToken"))
        {
            return PasswordResetConfirmationStatus.InvalidVerification;
        }

        if (errors.Length > 0 &&
            errors.All(error => error.Code.StartsWith(
                "Password",
                StringComparison.Ordinal)))
        {
            return PasswordResetConfirmationStatus.InvalidPassword;
        }

        return PasswordResetConfirmationStatus.UpdateFailed;
    }
}

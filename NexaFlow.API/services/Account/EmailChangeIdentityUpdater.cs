using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class EmailChangeIdentityUpdater(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    AccountVerificationTokenService tokenService)
{
    public async Task<EmailChangeConfirmationStatus> UpdateAsync(
        ApplicationUser user,
        PendingEmailChange request,
        string? encodedToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Email change identity updates require " +
                "an active database transaction.");
        }

        if (!user.IsActive)
        {
            return EmailChangeConfirmationStatus
                .InactiveAccount;
        }

        if (!tokenService.TryDecodeToken(
                encodedToken,
                out var token))
        {
            return EmailChangeConfirmationStatus
                .InvalidVerification;
        }

        var emailOwner = await userManager
            .FindByEmailAsync(request.NewEmail);

        if (emailOwner is not null &&
            emailOwner.Id != user.Id)
        {
            return EmailChangeConfirmationStatus
                .EmailUnavailable;
        }

        var usernameOwner = await userManager
            .FindByNameAsync(request.NewEmail);

        if (usernameOwner is not null &&
            usernameOwner.Id != user.Id)
        {
            return EmailChangeConfirmationStatus
                .EmailUnavailable;
        }

        var originalSecurityStamp =
            user.SecurityStamp;

        var emailResult = await userManager
            .ChangeEmailAsync(
                user,
                request.NewEmail,
                token);

        if (!emailResult.Succeeded)
        {
            return MapFailure(emailResult);
        }

        var usernameResult = await userManager
            .SetUserNameAsync(
                user,
                request.NewEmail);

        if (!usernameResult.Succeeded)
        {
            return MapFailure(usernameResult);
        }

        if (string.Equals(
                originalSecurityStamp,
                user.SecurityStamp,
                StringComparison.Ordinal))
        {
            var stampResult = await userManager
                .UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                return MapFailure(stampResult);
            }
        }

        if (!user.EmailConfirmed ||
            !string.Equals(
                user.Email,
                request.NewEmail,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.UserName,
                request.NewEmail,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.NormalizedEmail,
                request.NormalizedNewEmail,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.NormalizedUserName,
                userManager.NormalizeName(
                    request.NewEmail),
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                user.SecurityStamp) ||
            string.Equals(
                originalSecurityStamp,
                user.SecurityStamp,
                StringComparison.Ordinal))
        {
            return EmailChangeConfirmationStatus
                .UpdateFailed;
        }

        return EmailChangeConfirmationStatus.Success;
    }

    private static EmailChangeConfirmationStatus MapFailure(
        IdentityResult result)
    {
        var errors = result.Errors.ToArray();

        if (errors.Any(error =>
                error.Code == "ConcurrencyFailure"))
        {
            return EmailChangeConfirmationStatus
                .ConcurrentModification;
        }

        if (errors.Any(error =>
                error.Code == "DuplicateEmail" ||
                error.Code == "DuplicateUserName"))
        {
            return EmailChangeConfirmationStatus
                .EmailUnavailable;
        }

        if (errors.Any(error =>
                error.Code == "InvalidToken"))
        {
            return EmailChangeConfirmationStatus
                .InvalidVerification;
        }

        return EmailChangeConfirmationStatus.UpdateFailed;
    }
}
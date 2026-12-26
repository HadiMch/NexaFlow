using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationIdentityUpdater(
    AppDbContext db,
    UserManager<ApplicationUser> users)
{
    public async Task<AccountRegistrationConfirmationStatus> UpdateAsync(
        ApplicationUser user,
        PendingAccountRegistration registration,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(registration);

        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Registration identity confirmation requires a transaction.");
        }

        if (!user.IsActive ||
            user.EmailConfirmed ||
            user.TwoFactorEnabled ||
            user.Id != registration.UserId ||
            user.Email != registration.Email ||
            user.NormalizedEmail != registration.NormalizedEmail ||
            user.SecurityStamp != registration.SecurityStamp ||
            string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return AccountRegistrationConfirmationStatus
                .InvalidVerification;
        }

        var previousStamp = user.SecurityStamp;
        var previousPasswordHash = user.PasswordHash;

        user.EmailConfirmed = true;
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;

        var result = await users.UpdateSecurityStampAsync(user);

        ct.ThrowIfCancellationRequested();

        if (!result.Succeeded)
        {
            return result.Errors.Any(error =>
                error.Code == "ConcurrencyFailure")
                ? AccountRegistrationConfirmationStatus
                    .ConcurrentModification
                : AccountRegistrationConfirmationStatus
                    .UpdateFailed;
        }

        if (!user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            user.SecurityStamp == previousStamp ||
            user.PasswordHash != previousPasswordHash ||
            user.Email != registration.Email ||
            user.NormalizedEmail != registration.NormalizedEmail)
        {
            return AccountRegistrationConfirmationStatus.UpdateFailed;
        }

        return AccountRegistrationConfirmationStatus.Success;
    }
}

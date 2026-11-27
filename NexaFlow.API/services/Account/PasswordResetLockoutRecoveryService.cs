using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetLockoutRecoveryService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager)
{
    public async Task<IdentityResult> ClearAsync(
        ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Lockout recovery requires an active transaction.");
        }

        if (!user.IsActive || !user.EmailConfirmed)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InactiveAccount",
                Description = "The account is unavailable."
            });
        }

        if (!userManager.SupportsUserLockout)
        {
            return IdentityResult.Success;
        }

        if (user.AccessFailedCount != 0)
        {
            var result = await userManager
                .ResetAccessFailedCountAsync(user);

            if (!result.Succeeded)
            {
                return result;
            }
        }

        if (user.LockoutEnd is not null)
        {
            var result = await userManager
                .SetLockoutEndDateAsync(user, null);

            if (!result.Succeeded)
            {
                return result;
            }
        }

        return IdentityResult.Success;
    }
}

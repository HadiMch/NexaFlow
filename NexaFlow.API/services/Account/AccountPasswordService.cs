using Microsoft.AspNetCore.Identity;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountPasswordService(
    UserManager<ApplicationUser> userManager)
{
    public async Task<IdentityResult> ChangePasswordAsync(
        ApplicationUser user,
        ChangePasswordDto request)
    {
        if (!user.IsActive)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InactiveAccount",
                Description = "The account is inactive."
            });
        }

        if (string.Equals(
            request.CurrentPassword,
            request.NewPassword,
            StringComparison.Ordinal))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordUnchanged",
                Description =
                    "The new password must differ from the current password."
            });
        }

        return await userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);
    }
}
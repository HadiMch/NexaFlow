using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetTokenService(
    UserManager<ApplicationUser> userManager)
{
    public async Task<string> GenerateAsync(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Id) ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            throw new ArgumentException(
                "A valid active and confirmed account is required.",
                nameof(user));
        }

        return await userManager.GeneratePasswordResetTokenAsync(user);
    }
}

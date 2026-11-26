using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetEligibilityService(
    UserManager<ApplicationUser> userManager)
{
    public async Task<ApplicationUser?> FindEligibleAccountAsync(
        string? email,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(email) ||
            email.Length > 254 ||
            email.Any(char.IsControl))
        {
            return null;
        }

        var trimmedEmail = email.Trim();

        if (!EmailAddressValidator.IsValid(trimmedEmail))
        {
            return null;
        }

        var user = await userManager.FindByEmailAsync(trimmedEmail);

        cancellationToken.ThrowIfCancellationRequested();

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            return null;
        }

        if (!await userManager.HasPasswordAsync(user))
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        return user;
    }
}

using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationUserFactory(
    TimeProvider timeProvider)
{
    public ApplicationUser Create(
        string email,
        string displayName)
    {
        if (!AccountRegistrationValidation.IsValidEmail(email))
        {
            throw new ArgumentException(
                "A valid email address is required.",
                nameof(email));
        }

        if (!AccountRegistrationValidation.IsValidDisplayName(displayName))
        {
            throw new ArgumentException(
                "A valid display name is required.",
                nameof(displayName));
        }

        var address = email.Trim();

        return new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = address,
            Email = address,
            DisplayName = displayName.Trim(),
            EmailConfirmed = false,
            IsActive = true,
            LockoutEnabled = true,
            TwoFactorEnabled = false,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };
    }
}

using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationUserFactory(
    TimeProvider timeProvider)
{
    public ApplicationUser Create(string email)
    {
        if (!AccountRegistrationValidation.IsValidEmail(email))
        {
            throw new ArgumentException(
                "A valid email address is required.",
                nameof(email));
        }

        var address = email.Trim();

        return new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = address,
            Email = address,
            EmailConfirmed = false,
            IsActive = true,
            LockoutEnabled = true,
            TwoFactorEnabled = false,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };
    }
}

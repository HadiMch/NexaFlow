using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public static class AccountRegistrationResendEligibility
{
    public static bool IsEligible(
        ApplicationUser user,
        PendingAccountRegistration registration,
        AccountRegistrationOptions options,
        DateTime now)
    {
        if (!user.IsActive ||
            user.EmailConfirmed ||
            user.TwoFactorEnabled ||
            string.IsNullOrWhiteSpace(user.PasswordHash) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            string.IsNullOrWhiteSpace(user.NormalizedEmail) ||
            !AccountRegistrationValidation.IsValidEmail(user.Email))
        {
            return false;
        }

        if (registration.Id == Guid.Empty ||
            registration.ConcurrencyStamp == Guid.Empty ||
            registration.UserId != user.Id ||
            registration.Email != user.Email ||
            registration.NormalizedEmail != user.NormalizedEmail ||
            registration.SecurityStamp != user.SecurityStamp ||
            registration.ConsumedAt is not null ||
            registration.CancelledAt is not null ||
            registration.CreatedAt > now ||
            registration.ExpiresAt <= registration.CreatedAt ||
            !AccountRegistrationValidation.IsValidWorkspaceName(
                registration.WorkspaceName))
        {
            return false;
        }

        if (user.CreatedAt > now ||
            user.CreatedAt.AddHours(
                options.UnverifiedAccountRetentionHours) <= now)
        {
            return false;
        }

        if (registration.CreatedAt.AddMinutes(
                options.ResendCooldownMinutes) > now)
        {
            return false;
        }

        return true;
    }
}

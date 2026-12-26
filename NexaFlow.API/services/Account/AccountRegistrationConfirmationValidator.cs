using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationConfirmationValidator(
    UserManager<ApplicationUser> users,
    AccountRegistrationTokenService tokens,
    TimeProvider timeProvider)
{
    public async Task<bool> ValidateAsync(
        ApplicationUser user,
        PendingAccountRegistration registration,
        string? token,
        string? password,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(registration);

        ct.ThrowIfCancellationRequested();

        if (!user.IsActive ||
            user.EmailConfirmed ||
            user.TwoFactorEnabled ||
            string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.PasswordHash) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            string.IsNullOrWhiteSpace(user.NormalizedEmail) ||
            !AccountRegistrationValidation.IsValidEmail(user.Email))
        {
            return false;
        }

        if (registration.Id == Guid.Empty ||
            registration.ConcurrencyStamp == Guid.Empty ||
            registration.ConsumedAt is not null ||
            registration.CancelledAt is not null ||
            !AccountRegistrationValidation.IsValidWorkspaceName(
                registration.WorkspaceName))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (registration.CreatedAt > now ||
            registration.ExpiresAt <= now ||
            registration.ExpiresAt <= registration.CreatedAt)
        {
            return false;
        }

        if (!string.Equals(
                user.Id,
                registration.UserId,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.Email,
                registration.Email,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.NormalizedEmail,
                registration.NormalizedEmail,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.SecurityStamp,
                registration.SecurityStamp,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!tokens.IsValidToken(token) ||
            !tokens.MatchesToken(
                token!, registration.TokenHash) ||
            !AccountRegistrationValidation.IsValidPassword(password))
        {
            return false;
        }

        if (user.LockoutEnabled &&
            user.LockoutEnd is not null &&
            user.LockoutEnd > timeProvider.GetUtcNow())
        {
            return false;
        }

        // Verify without modifying the tracked Identity account.
        // Confirmation must not implicitly rehash or update passwords.
        var result = users.PasswordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password!);

        ct.ThrowIfCancellationRequested();

        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}

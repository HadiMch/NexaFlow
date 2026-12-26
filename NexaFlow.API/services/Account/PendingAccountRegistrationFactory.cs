using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class PendingAccountRegistrationFactory(
    AccountRegistrationTokenService tokens,
    IOptions<AccountRegistrationOptions> registrationOptions,
    TimeProvider timeProvider)
{
    public PendingAccountRegistration Create(
        ApplicationUser user,
        string workspaceName,
        string token)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.IsActive ||
            user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.Email) ||
            string.IsNullOrWhiteSpace(user.NormalizedEmail) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new InvalidOperationException(
                "The account is not eligible for registration verification.");
        }

        if (!AccountRegistrationValidation.IsValidEmail(user.Email))
        {
            throw new ArgumentException("Invalid account email.");
        }

        if (!AccountRegistrationValidation.IsValidWorkspaceName(workspaceName))
        {
            throw new ArgumentException(
                "Invalid workspace name.",
                nameof(workspaceName));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return new PendingAccountRegistration
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Email = user.Email,
            NormalizedEmail = user.NormalizedEmail,
            SecurityStamp = user.SecurityStamp,
            WorkspaceName = workspaceName.Trim(),
            TokenHash = tokens.HashToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                registrationOptions.Value.VerificationExpirationMinutes),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}

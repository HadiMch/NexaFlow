using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PendingEmailChangeFactory(
    AccountVerificationTokenService tokenService,
    IOptions<AccountSecurityOptions> securityOptions,
    TimeProvider timeProvider)
{
    private readonly AccountSecurityOptions options =
        securityOptions.Value;

    public PendingEmailChange Create(
        ApplicationUser user,
        string newEmail,
        string normalizedNewEmail,
        string token)
    {
        if (!user.IsActive ||
            string.IsNullOrWhiteSpace(user.Id) ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            throw new ArgumentException(
                "A valid active account is required.",
                nameof(user));
        }

        if (!EmailAddressValidator.IsValid(newEmail))
        {
            throw new ArgumentException(
                "A valid new email address is required.",
                nameof(newEmail));
        }

        if (string.IsNullOrWhiteSpace(normalizedNewEmail) ||
            normalizedNewEmail.Length > 256 ||
            normalizedNewEmail.Any(char.IsControl))
        {
            throw new ArgumentException(
                "A valid normalized email address is required.",
                nameof(normalizedNewEmail));
        }

        if (string.Equals(
            user.NormalizedEmail,
            normalizedNewEmail,
            StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The new email must differ from the current email.",
                nameof(newEmail));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return new PendingEmailChange
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = newEmail,
            NormalizedNewEmail = normalizedNewEmail,
            TokenHash = tokenService.HashToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                options.EmailChangeExpirationMinutes),
            ConsumedAt = null,
            CancelledAt = null,
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
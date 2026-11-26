using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PendingPasswordResetFactory(
    AccountVerificationTokenService tokenService,
    IOptions<AccountSecurityOptions> securityOptions,
    TimeProvider timeProvider)
{
    private readonly AccountSecurityOptions options =
        securityOptions.Value;

    public PendingPasswordReset Create(
        ApplicationUser user,
        string token)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Id) ||
            user.Id.Length > 450 ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            throw new ArgumentException(
                "A valid active and confirmed account is required.",
                nameof(user));
        }

        if (string.IsNullOrWhiteSpace(token) ||
            token.Length >
                AccountVerificationTokenService.MaxEncodedTokenLength ||
            token.Any(char.IsControl))
        {
            throw new ArgumentException(
                "A valid verification token is required.",
                nameof(token));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return new PendingPasswordReset
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OriginalEmail = user.Email!,
            TokenHash = tokenService.HashToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                options.PasswordResetExpirationMinutes),
            ConsumedAt = null,
            CancelledAt = null,
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}

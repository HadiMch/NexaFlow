using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaEnrollmentFactory(
    AccountMfaAuthenticatorKeyService keys,
    AccountMfaKeyProtector protector,
    TimeProvider timeProvider)
{
    public (
        AccountMfaAuthenticator Authenticator,
        AccountMfaEnrollmentResult Result)
        Create(ApplicationUser user, Guid sessionId)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            user.TwoFactorEnabled ||
            string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.Email) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            sessionId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The account is not eligible for MFA enrollment.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var key = keys.GenerateKey();

        var authenticator = new AccountMfaAuthenticator
        {
            UserId = user.Id,
            ProtectedKey = protector.Protect(user.Id, key),
            EnrollmentSecurityStamp = user.SecurityStamp,
            EnrollmentSessionId = sessionId,
            CreatedAt = now,
            EnrollmentExpiresAt =
                now.Add(AccountMfaSecurity.EnrollmentLifetime)
        };

        var result = new AccountMfaEnrollmentResult(
            key,
            keys.BuildEnrollmentUri(user.Email, key),
            authenticator.EnrollmentExpiresAt);

        return (authenticator, result);
    }
}

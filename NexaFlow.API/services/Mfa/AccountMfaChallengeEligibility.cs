using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaChallengeEligibility(
    TimeProvider timeProvider)
{
    public bool IsEligible(
        AccountMfaChallenge challenge,
        ApplicationUser account)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return account.IsActive &&
            account.EmailConfirmed &&
            account.TwoFactorEnabled &&
            account.LockoutEnabled &&
            !string.IsNullOrWhiteSpace(account.SecurityStamp) &&
            string.Equals(
                challenge.UserId,
                account.Id,
                StringComparison.Ordinal) &&
            string.Equals(
                challenge.SecurityStamp,
                account.SecurityStamp,
                StringComparison.Ordinal) &&
            challenge.ConsumedAt is null &&
            challenge.CancelledAt is null &&
            challenge.CreatedAt <= now &&
            challenge.ExpiresAt > now &&
            challenge.FailedAttempts >= 0 &&
            challenge.FailedAttempts <
                AccountMfaSecurity.MaximumChallengeAttempts;
    }
}

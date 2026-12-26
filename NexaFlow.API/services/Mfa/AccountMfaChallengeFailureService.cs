using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaChallengeFailureService(
    AppDbContext db,
    AccountMfaReauthenticationService reauthentication,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task RecordAsync(
        ApplicationUser account,
        AccountMfaChallenge challenge,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Challenge failure accounting requires a transaction.");
        }

        if (!string.Equals(
                challenge.UserId,
                account.Id,
                StringComparison.Ordinal) ||
            challenge.ConsumedAt is not null ||
            challenge.CancelledAt is not null ||
            challenge.FailedAttempts >=
                AccountMfaSecurity.MaximumChallengeAttempts)
        {
            throw new InvalidOperationException(
                "Invalid MFA challenge state.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        challenge.FailedAttempts++;

        await reauthentication.RecordFailureAsync(account);

        if (challenge.FailedAttempts >=
                AccountMfaSecurity.MaximumChallengeAttempts ||
            await users.IsLockedOutAsync(account))
        {
            challenge.CancelledAt =
                now < challenge.CreatedAt
                    ? challenge.CreatedAt
                    : now;
        }

        await db.SaveChangesAsync(ct);
    }
}

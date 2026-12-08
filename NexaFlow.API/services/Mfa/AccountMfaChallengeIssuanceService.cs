using NexaFlow.API.Services.SecurityActivity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaChallengeIssuanceService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaReauthenticationService reauthentication,
    AccountMfaChallengeTokenService tokens,
    AccountMfaChallengeRetentionService retention,
    AccountSecurityEventWriter eventWriter,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task<
        AccountMfaOperationResult<AccountMfaChallengeResult>>
        IssueAsync(
            string userId,
            string? password,
            CancellationToken ct)
    {
        if (!options.Value.Enabled)
            return Failure(AccountMfaOperationStatus.Disabled);

        return await transaction.ExecuteAsync(
            async token =>
            {
                var account =
                    await accountLock.AcquireAsync(userId, token);

                if (account is null ||
                    !account.IsActive ||
                    !account.EmailConfirmed ||
                    string.IsNullOrWhiteSpace(account.SecurityStamp))
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidAccount);
                }

                if (!account.TwoFactorEnabled)
                    return Failure(
                        AccountMfaOperationStatus.NotEnabled);

                if (!account.LockoutEnabled ||
                    await users.IsLockedOutAsync(account))
                {
                    var remainingSeconds = AccountMfaLockoutDuration.GetRemainingSeconds(
                        await users.GetLockoutEndDateAsync(account),
                        timeProvider.GetUtcNow());

                    return Failure(
                        AccountMfaOperationStatus.LockedOut,
                        remainingSeconds);
                }

                if (!await reauthentication.VerifyPasswordAsync(
                    account, password))
                {
                    eventWriter.Add(
                        account.Id,
                        AccountSecurityEventType.SignInFailed);

                    await db.SaveChangesAsync(token);

                    return Failure(
                        AccountMfaOperationStatus.InvalidPassword);
                }

                var hasAuthenticator =
                    await db.AccountMfaAuthenticators
                        .AnyAsync(item =>
                            item.UserId == userId &&
                            item.EnabledAt != null &&
                            item.LastAcceptedTimeStep != null,
                            token);

                if (!hasAuthenticator)
                    return Failure(
                        AccountMfaOperationStatus.VerificationUnavailable);

                var now = timeProvider.GetUtcNow().UtcDateTime;

                await retention.CleanupAsync(userId, token);

                var activeChallenges =
                    await db.AccountMfaChallenges
                        .CountAsync(item =>
                            item.UserId == userId &&
                            item.SecurityStamp == account.SecurityStamp &&
                            item.ConsumedAt == null &&
                            item.CancelledAt == null &&
                            item.ExpiresAt > now,
                            token);

                if (activeChallenges >= 5)
                {
                    return Failure(
                        AccountMfaOperationStatus.VerificationUnavailable);
                }

                var challengeToken = tokens.Generate();

                if (!AccountMfaChallengeTokenService.TryHash(
                    challengeToken, out var hash))
                {
                    throw new InvalidOperationException(
                        "Unable to generate an MFA challenge.");
                }

                var challenge = new AccountMfaChallenge
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    TokenHash = hash,
                    SecurityStamp = account.SecurityStamp,
                    CreatedAt = now,
                    ExpiresAt =
                        now.Add(AccountMfaSecurity.ChallengeLifetime)
                };

                db.AccountMfaChallenges.Add(challenge);

                return AccountMfaOperationResult<
                    AccountMfaChallengeResult>.Success(
                        new AccountMfaChallengeResult(
                            challengeToken,
                            challenge.ExpiresAt));
            },
            ct);
    }

    private static AccountMfaOperationResult<
        AccountMfaChallengeResult> Failure(
            AccountMfaOperationStatus status,
        int? retryAfterSeconds = null) =>
        AccountMfaOperationResult<
            AccountMfaChallengeResult>.Failure(status, retryAfterSeconds);
}

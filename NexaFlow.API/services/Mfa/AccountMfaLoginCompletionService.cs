using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaLoginCompletionService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaChallengeEligibility eligibility,
    AccountMfaChallengeFailureService failures,
    AccountMfaAuthenticatorVerifier authenticator,
    AccountMfaRecoveryCodeConsumer recoveryCodes,
    AccountSessionCreationService sessionCreation,
    AccountSecurityEventWriter eventWriter,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task<
        AccountMfaOperationResult<AccountMfaVerifiedSession>>
        CompleteAsync(
            string? challengeToken,
            string? code,
            bool useRecoveryCode,
            string? userAgent,
            CancellationToken ct)
    {
        if (!options.Value.Enabled)
            return Failure(AccountMfaOperationStatus.Disabled);

        if (!AccountMfaChallengeTokenService.TryHash(
            challengeToken, out var hash))
        {
            return Failure(
                AccountMfaOperationStatus.InvalidChallenge);
        }

        return await transaction.ExecuteAsync(
            async token =>
            {
                var userId = await db.AccountMfaChallenges
                    .AsNoTracking()
                    .Where(item => item.TokenHash == hash)
                    .Select(item => item.UserId)
                    .SingleOrDefaultAsync(token);

                if (userId is null)
                    return Failure(
                        AccountMfaOperationStatus.InvalidChallenge);

                var account =
                    await accountLock.AcquireAsync(userId, token);

                if (account is null)
                    return Failure(
                        AccountMfaOperationStatus.InvalidChallenge);

                var challenge = await db.AccountMfaChallenges
                    .SingleOrDefaultAsync(
                        item =>
                            item.TokenHash == hash &&
                            item.UserId == userId,
                        token);

                if (challenge is null ||
                    !eligibility.IsEligible(challenge, account))
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidChallenge);
                }

                if (await users.IsLockedOutAsync(account))
                {
                    var remainingSeconds =
                        AccountMfaLockoutDuration.GetRemainingSeconds(
                        await users.GetLockoutEndDateAsync(account),
                        timeProvider.GetUtcNow());

                    return Failure(
                        AccountMfaOperationStatus.LockedOut,
                        remainingSeconds);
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

                if (now < challenge.CreatedAt ||
                    now >= challenge.ExpiresAt)
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidChallenge);
                }

                var verified = useRecoveryCode
                    ? await recoveryCodes.TryConsumeAsync(
                        userId, code, token)
                    : await authenticator.TryVerifyAsync(
                        userId, code, token);

                if (!verified)
                {
                    await failures.RecordAsync(
                        account, challenge, token);

                    eventWriter.Add(
                        userId,
                        AccountSecurityEventType.SignInFailed,
                        userAgent: userAgent);

                    await db.SaveChangesAsync(token);

                    return Failure(
                        AccountMfaOperationStatus.InvalidCode);
                }

                challenge.ConsumedAt = now;

                account.LastLoginAt = now;

                var reset =
                    await users.ResetAccessFailedCountAsync(account);

                if (!reset.Succeeded)
                    throw new InvalidOperationException(
                        "Unable to reset authentication attempts.");

                var update = await users.UpdateAsync(account);

                if (!update.Succeeded)
                    throw new InvalidOperationException(
                        "Unable to complete MFA authentication.");

                var session = await sessionCreation.CreateAsync(
                    userId,
                    userAgent,
                    token, isPersistent: challenge.RememberMe);

                eventWriter.Add(
                    userId,
                    AccountSecurityEventType.SignInSucceeded,
                    session.Id,
                    session.UserAgent);

                await db.SaveChangesAsync(token);

                return AccountMfaOperationResult<
                    AccountMfaVerifiedSession>.Success(
                        new AccountMfaVerifiedSession(
                            account, session));
            },
            ct);
    }

    private static AccountMfaOperationResult<
        AccountMfaVerifiedSession> Failure(
            AccountMfaOperationStatus status,
            int? retryAfterSeconds = null) =>
        AccountMfaOperationResult<
            AccountMfaVerifiedSession>.Failure(status, retryAfterSeconds);
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaEnrollmentService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessions,
    AccountMfaReauthenticationService reauthentication,
    AccountMfaEnrollmentFactory factory,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task<
        AccountMfaOperationResult<AccountMfaEnrollmentResult>>
        BeginAsync(
            string userId,
            Guid sessionId,
            string expectedSecurityStamp,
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
                    !account.EmailConfirmed)
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidAccount);
                }

                if (!await sessions.IsEligibleAsync(
                    account,
                    sessionId,
                    expectedSecurityStamp,
                    token))
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidSession);
                }

                if (account.TwoFactorEnabled)
                    return Failure(
                        AccountMfaOperationStatus.AlreadyEnabled);

                if (await users.IsLockedOutAsync(account))
                    return Failure(
                        AccountMfaOperationStatus.LockedOut,
                        AccountMfaLockoutDuration.GetRemainingSeconds(
                            await users.GetLockoutEndDateAsync(account),
                            timeProvider.GetUtcNow()));

                if (!await reauthentication.VerifyPasswordAsync(
                    account, password))
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidPassword);
                }

                var existing = await db.AccountMfaAuthenticators
                    .SingleOrDefaultAsync(
                        item => item.UserId == userId,
                        token);

                if (existing?.EnabledAt is not null)
                    return Failure(
                        AccountMfaOperationStatus.AlreadyEnabled);

                var (authenticator, result) =
                    factory.Create(account, sessionId);

                if (existing is null)
                {
                    db.AccountMfaAuthenticators.Add(authenticator);
                }
                else
                {
                    existing.ProtectedKey =
                        authenticator.ProtectedKey;

                    existing.EnrollmentSecurityStamp =
                        authenticator.EnrollmentSecurityStamp;

                    existing.EnrollmentSessionId =
                        authenticator.EnrollmentSessionId;

                    existing.CreatedAt =
                        authenticator.CreatedAt;

                    existing.EnrollmentExpiresAt =
                        authenticator.EnrollmentExpiresAt;

                    existing.LastAcceptedTimeStep = null;
                }

                return AccountMfaOperationResult<
                    AccountMfaEnrollmentResult>.Success(result);
            },
            ct);
    }

    private static AccountMfaOperationResult<
        AccountMfaEnrollmentResult> Failure(
            AccountMfaOperationStatus status,
            int? retryAfterSeconds = null) =>
        AccountMfaOperationResult<
            AccountMfaEnrollmentResult>.Failure(status, retryAfterSeconds);
}

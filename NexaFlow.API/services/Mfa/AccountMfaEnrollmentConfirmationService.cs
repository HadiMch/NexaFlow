using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaEnrollmentConfirmationService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessions,
    AccountMfaReauthenticationService reauthentication,
    AccountMfaKeyProtector protector,
    AccountMfaTotpService totp,
    AccountMfaRecoveryCodeWriter recoveryCodes,
    AccountVerificationInvalidationService invalidation,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task<
        AccountMfaOperationResult<AccountMfaConfirmationResult>>
        ConfirmAsync(
            string userId,
            Guid sessionId,
            string expectedSecurityStamp,
            string? code,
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

                if (account.LockoutEnabled &&
                    await users.IsLockedOutAsync(account))
                {
                    return Failure(
                        AccountMfaOperationStatus.LockedOut,
                        AccountMfaLockoutDuration.GetRemainingSeconds(
                            await users.GetLockoutEndDateAsync(account),
                            timeProvider.GetUtcNow()));
                }

                var authenticator =
                    await db.AccountMfaAuthenticators
                        .SingleOrDefaultAsync(
                            item => item.UserId == userId,
                            token);

                var now = timeProvider.GetUtcNow().UtcDateTime;

                if (authenticator is null ||
                    authenticator.EnabledAt is not null ||
                    authenticator.CreatedAt > now ||
                    authenticator.EnrollmentExpiresAt <= now ||
                    authenticator.EnrollmentSessionId != sessionId ||
                    !string.Equals(
                        authenticator.EnrollmentSecurityStamp,
                        account.SecurityStamp,
                        StringComparison.Ordinal))
                {
                    return Failure(
                        AccountMfaOperationStatus.EnrollmentUnavailable);
                }

                if (!protector.TryUnprotect(
                    account.Id,
                    authenticator.ProtectedKey,
                    out var key))
                {
                    return Failure(
                        AccountMfaOperationStatus.EnrollmentUnavailable);
                }

                if (!totp.TryVerify(
                    key,
                    code,
                    authenticator.LastAcceptedTimeStep,
                    out var timeStep))
                {
                    await reauthentication.RecordFailureAsync(account);

                    return Failure(
                        AccountMfaOperationStatus.InvalidCode);
                }

                authenticator.EnabledAt = now;
                authenticator.LastAcceptedTimeStep = timeStep;

                account.TwoFactorEnabled = true;

                var previousStamp = account.SecurityStamp;

                var update =
                    await users.UpdateSecurityStampAsync(account);

                if (!update.Succeeded ||
                    string.IsNullOrWhiteSpace(account.SecurityStamp) ||
                    string.Equals(
                        previousStamp,
                        account.SecurityStamp,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Unable to enable MFA securely.");
                }

                var reset =
                    await users.ResetAccessFailedCountAsync(account);

                if (!reset.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to reset MFA verification attempts.");
                }

                await db.SaveChangesAsync(token);

                var generated =
                    await recoveryCodes.ReplaceAsync(userId, token);

                await invalidation.InvalidateAsync(
                    userId,
                    token,
                    AccountSecurityEventType.MfaEnabled);

                return AccountMfaOperationResult<
                    AccountMfaConfirmationResult>.Success(
                        new AccountMfaConfirmationResult(generated));
            },
            ct);
    }

    private static AccountMfaOperationResult<
        AccountMfaConfirmationResult> Failure(
            AccountMfaOperationStatus status,
            int? retryAfterSeconds = null) =>
        AccountMfaOperationResult<
            AccountMfaConfirmationResult>.Failure(status, retryAfterSeconds);
}

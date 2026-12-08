using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaManagementService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessions,
    AccountMfaReauthenticationService reauthentication,
    AccountMfaAuthenticatorVerifier authenticator,
    AccountMfaRecoveryCodeConsumer recoveryConsumer,
    AccountMfaRecoveryCodeWriter recoveryWriter,
    AccountVerificationInvalidationService invalidation,
    UserManager<ApplicationUser> users,
    TimeProvider timeProvider)
{
    public async Task<
        AccountMfaOperationResult<AccountMfaManagementResult>>
        ExecuteAsync(
            string userId,
            Guid sessionId,
            string expectedSecurityStamp,
            string? password,
            string? code,
            bool useRecoveryCode,
            AccountMfaManagementAction action,
            CancellationToken ct)
    {
        if (!Enum.IsDefined(action))
            throw new ArgumentOutOfRangeException(nameof(action));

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

                if (!account.TwoFactorEnabled)
                    return Failure(
                        AccountMfaOperationStatus.NotEnabled);

                if (account.LockoutEnabled &&
                    await users.IsLockedOutAsync(account))
                {
                    return Failure(
                        AccountMfaOperationStatus.LockedOut,
                        AccountMfaLockoutDuration.GetRemainingSeconds(
                            await users.GetLockoutEndDateAsync(account),
                            timeProvider.GetUtcNow()));
                }

                if (!await reauthentication.VerifyPasswordAsync(
                    account, password))
                {
                    return Failure(
                        AccountMfaOperationStatus.InvalidPassword);
                }

                var hasAuthenticator =
                    await db.AccountMfaAuthenticators.AnyAsync(
                        item =>
                            item.UserId == userId &&
                            item.EnabledAt != null &&
                            item.LastAcceptedTimeStep != null,
                        token);

                if (!hasAuthenticator)
                    return Failure(
                        AccountMfaOperationStatus.VerificationUnavailable);

                var verified = useRecoveryCode
                    ? await recoveryConsumer.TryConsumeAsync(
                        userId, code, token)
                    : await authenticator.TryVerifyAsync(
                        userId, code, token);

                if (!verified)
                {
                    await reauthentication.RecordFailureAsync(account);

                    return Failure(
                        AccountMfaOperationStatus.InvalidCode);
                }

                IReadOnlyList<string> generated =
                    Array.Empty<string>();

                if (action == AccountMfaManagementAction.Disable)
                {
                    account.TwoFactorEnabled = false;

                    await db.AccountMfaRecoveryCodes
                        .Where(item => item.UserId == userId)
                        .ExecuteDeleteAsync(token);

                    await db.AccountMfaAuthenticators
                        .Where(item => item.UserId == userId)
                        .ExecuteDeleteAsync(token);
                }
                else
                {
                    generated = await recoveryWriter.ReplaceAsync(
                        userId, token);
                }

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
                        "Unable to complete MFA security change.");
                }

                var reset =
                    await users.ResetAccessFailedCountAsync(account);

                if (!reset.Succeeded)
                    throw new InvalidOperationException(
                        "Unable to reset MFA attempts.");

                await db.SaveChangesAsync(token);

                var eventType =
                    action == AccountMfaManagementAction.Disable
                        ? AccountSecurityEventType.MfaDisabled
                        : AccountSecurityEventType.MfaRecoveryCodesRegenerated;

                await invalidation.InvalidateAsync(
                    userId,
                    token,
                    eventType);

                return AccountMfaOperationResult<
                    AccountMfaManagementResult>.Success(
                        new AccountMfaManagementResult(generated));
            },
            ct);
    }

    private static AccountMfaOperationResult<
        AccountMfaManagementResult> Failure(
            AccountMfaOperationStatus status,
            int? retryAfterSeconds = null) =>
        AccountMfaOperationResult<
            AccountMfaManagementResult>.Failure(status, retryAfterSeconds);
}

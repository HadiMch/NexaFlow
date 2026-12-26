using Fido2NetLib;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Services.Account;

internal sealed class AccountDeactivationService(
    AppDbContext db,
    AccountMfaTransaction transaction,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessions,
    AccountMfaReauthenticationService reauthentication,
    IServiceProvider services,
    AccountMfaRecoveryCodeConsumer recoveryCodes,
    AccountDeactivationOwnershipGuard ownership,
    AccountVerificationInvalidationService invalidation,
    AccountPasskeyDeactivationVerifier passkeyVerifier,
    UserManager<ApplicationUser> users) : IAccountDeactivationService
{
    public async Task<AccountDeactivationStatus> DeactivateAsync(
        string userId,
        Guid sessionId,
        string expectedSecurityStamp,
        string? password,
        string? code,
        bool useRecoveryCode,
        CancellationToken ct,
        Guid? passkeyCeremonyId = null,
        AuthenticatorAssertionRawResponse? passkeyAssertion = null)
    {
        return await transaction.ExecuteAsync(
            async token =>
            {
                var passkeyAttempt =
                    passkeyCeremonyId.HasValue ||
                    passkeyAssertion is not null;

                var validPasskeyPayload =
                    passkeyCeremonyId is { } ceremonyId &&
                    ceremonyId != Guid.Empty &&
                    passkeyAssertion?.RawId is { Length: > 0 };

                AccountPasskey? lockedPasskey = null;

                // Credential-first lock order, matching passkey authentication.
                if (passkeyAttempt && validPasskeyPayload)
                {
                    lockedPasskey =
                        await AccountPasskeyCredentialLock.LockActiveAsync(
                            db,
                            passkeyAssertion!.RawId,
                            token);
                }

                var account = await accountLock.AcquireAsync(
                    userId,
                    token);

                if (account is null ||
                    !account.IsActive ||
                    !account.EmailConfirmed)
                {
                    return AccountDeactivationStatus.InvalidAccount;
                }

                if (!await sessions.IsEligibleAsync(
                    account,
                    sessionId,
                    expectedSecurityStamp,
                    token))
                {
                    return AccountDeactivationStatus.InvalidSession;
                }

                if (await users.IsLockedOutAsync(account))
                    return AccountDeactivationStatus.LockedOut;

                if (!await reauthentication.VerifyPasswordAsync(
                    account,
                    password))
                {
                    return AccountDeactivationStatus.InvalidPassword;
                }

                if (await ownership.HasOwnedWorkspacesAsync(
                    userId,
                    token))
                {
                    return AccountDeactivationStatus.OwnsWorkspaces;
                }

                var hasActivePasskey = await db.Set<AccountPasskey>()
                    .AnyAsync(
                        item =>
                            item.UserId == userId &&
                            item.RevokedAt == null,
                        token);

                var secondFactorRequired =
                    account.TwoFactorEnabled || hasActivePasskey;

                if (secondFactorRequired)
                {
                    bool verified;

                    if (passkeyAttempt)
                    {
                        verified =
                            validPasskeyPayload &&
                            lockedPasskey is not null &&
                            lockedPasskey.UserId == userId &&
                            await passkeyVerifier.VerifyAsync(
                                account,
                                sessionId,
                                passkeyCeremonyId!.Value,
                                lockedPasskey,
                                passkeyAssertion!,
                                token);
                    }
                    else if (account.TwoFactorEnabled)
                    {
                        var hasAuthenticator =
                            await db.AccountMfaAuthenticators.AnyAsync(
                                item =>
                                    item.UserId == userId &&
                                    item.EnabledAt != null &&
                                    item.LastAcceptedTimeStep != null,
                                token);

                        if (!hasAuthenticator)
                        {
                            return AccountDeactivationStatus
                                .VerificationUnavailable;
                        }

                        verified = useRecoveryCode
                            ? await recoveryCodes.TryConsumeAsync(
                                userId,
                                code,
                                token)
                            : await services
                                .GetRequiredService<
                                    AccountMfaAuthenticatorVerifier>()
                                .TryVerifyAsync(
                                    userId,
                                    code,
                                    token);
                    }
                    else
                    {
                        verified = false;
                    }

                    if (!verified)
                    {
                        await reauthentication.RecordFailureAsync(
                            account);

                        return AccountDeactivationStatus
                            .InvalidSecondFactor;
                    }
                }

                var previousStamp = account.SecurityStamp;

                account.IsActive = false;

                var updated =
                    await users.UpdateSecurityStampAsync(account);

                if (!updated.Succeeded ||
                    string.IsNullOrWhiteSpace(account.SecurityStamp) ||
                    string.Equals(
                        previousStamp,
                        account.SecurityStamp,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Unable to deactivate account securely.");
                }

                await invalidation.InvalidateAsync(
                    userId,
                    token,
                    AccountSecurityEventType.AccountDeactivated);

                return AccountDeactivationStatus.Success;
            },
            ct);
    }
}

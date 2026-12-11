using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Passkeys;

internal sealed class AccountPasskeyDeactivationVerifier(
    AppDbContext db,
    IAccountPasskeyAssertionVerifier assertionVerifier,
    TimeProvider timeProvider)
{
    public async Task<bool> VerifyAsync(
        ApplicationUser account,
        Guid sessionId,
        Guid ceremonyId,
        AccountPasskey passkey,
        AuthenticatorAssertionRawResponse response,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Passkey reauthentication requires a transaction.");

        if (!account.IsActive ||
            !account.EmailConfirmed ||
            string.IsNullOrWhiteSpace(account.SecurityStamp) ||
            sessionId == Guid.Empty ||
            ceremonyId == Guid.Empty ||
            passkey.UserId != account.Id ||
            passkey.RevokedAt != null ||
            response.RawId is null ||
            !response.RawId.SequenceEqual(passkey.CredentialId))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow();

        var ceremony = await db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item =>
                    item.Id == ceremonyId &&
                    item.UserId == account.Id &&
                    item.SessionId == sessionId &&
                    item.SecurityStamp == account.SecurityStamp &&
                    item.Purpose ==
                        AccountPasskeyCeremonyPurpose.AccountDeactivation &&
                    item.ConsumedAt == null &&
                    item.CreatedAt <= now &&
                    item.ExpiresAt > now,
                ct);

        if (ceremony is null ||
            !string.Equals(
                AccountPasskeyChallenge.HashFromOptions(
                    ceremony.OptionsJson),
                ceremony.ChallengeHash,
                StringComparison.Ordinal))
        {
            return false;
        }

        var assertionOptions =
            AssertionOptions.FromJson(ceremony.OptionsJson);

        var counter = await assertionVerifier.VerifyAsync(
            response,
            assertionOptions,
            passkey,
            AccountPasskeyChallenge.CreateUserHandle(account.Id),
            ct);

        if (!AccountPasskeyAssertionState.TryValidate(
            response.Response?.AuthenticatorData,
            passkey.BackupEligible,
            passkey.SignatureCounter,
            counter,
            out var backupState))
        {
            return false;
        }

        now = timeProvider.GetUtcNow();

        var consumed = await db.Set<AccountPasskeyCeremony>()
            .Where(item =>
                item.Id == ceremonyId &&
                item.UserId == account.Id &&
                item.SessionId == sessionId &&
                item.SecurityStamp == account.SecurityStamp &&
                item.Purpose ==
                    AccountPasskeyCeremonyPurpose.AccountDeactivation &&
                item.ConsumedAt == null &&
                item.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    item => item.ConsumedAt, now),
                ct);

        if (consumed != 1)
            return false;

        var updated = await db.Set<AccountPasskey>()
            .Where(item =>
                item.Id == passkey.Id &&
                item.UserId == account.Id &&
                item.RevokedAt == null &&
                item.SignatureCounter == passkey.SignatureCounter)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.SignatureCounter, counter)
                    .SetProperty(
                        item => item.BackupState, backupState)
                    .SetProperty(
                        item => item.LastUsedAt, now),
                ct);

        if (updated != 1)
        {
            throw new InvalidOperationException(
                "Unable to complete passkey reauthentication.");
        }

        return true;
    }
}

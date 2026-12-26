using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Services.Passkeys;

public sealed record AccountPasskeyAuthenticatedSession(
    ApplicationUser Account,
    AccountSession Session);

public sealed class AccountPasskeyAuthenticationService(
    AppDbContext db,
    IAccountPasskeyAssertionVerifier assertionVerifier,
    AccountSessionCreationService sessionCreation,
    AccountSecurityEventWriter eventWriter,
    TimeProvider timeProvider)
{
    public async Task<AccountPasskeyAuthenticatedSession?> CompleteAsync(
        Guid ceremonyId,
        AuthenticatorAssertionRawResponse response,
        string? userAgent,
        CancellationToken ct)
    {
        if (ceremonyId == Guid.Empty || response is null)
            return null;

        var now = timeProvider.GetUtcNow();

        var ceremony = await db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == ceremonyId &&
                     x.Purpose == AccountPasskeyCeremonyPurpose.Authentication &&
                     x.ConsumedAt == null &&
                     x.ExpiresAt > now,
                ct);

        if (ceremony is null ||
            !string.Equals(
                AccountPasskeyChallenge.HashFromOptions(ceremony.OptionsJson),
                ceremony.ChallengeHash,
                StringComparison.Ordinal))
            return null;

        var consumed = await db.Set<AccountPasskeyCeremony>()
            .Where(x =>
                x.Id == ceremonyId &&
                x.Purpose == AccountPasskeyCeremonyPurpose.Authentication &&
                x.ConsumedAt == null &&
                x.ExpiresAt > now &&
                x.RememberMe == ceremony.RememberMe)
            .ExecuteUpdateAsync(
                update => update.SetProperty(x => x.ConsumedAt, now),
                ct);

        if (consumed != 1)
            return null;

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var passkey =
            await AccountPasskeyCredentialLock.LockActiveAsync(
                db,
                response.RawId,
                ct);

        if (passkey is null)
            return null;

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {passkey.UserId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        var account = accounts.SingleOrDefault();

        if (account is null ||
            !account.IsActive ||
            !account.EmailConfirmed ||
            string.IsNullOrWhiteSpace(account.SecurityStamp))
            return null;

        var assertionOptions =
            AssertionOptions.FromJson(ceremony.OptionsJson);

        var expectedHandle =
            AccountPasskeyChallenge.CreateUserHandle(account.Id);

        var verifiedSignCount =
            await assertionVerifier.VerifyAsync(
                response,
                assertionOptions,
                passkey,
                expectedHandle,
                ct);

        if (!AccountPasskeyAssertionState.TryValidate(
            response.Response?.AuthenticatorData,
            passkey.BackupEligible,
            passkey.SignatureCounter,
            verifiedSignCount,
            out var backupState))
        {
            return null;
        }

        var updated = await db.Set<AccountPasskey>()
            .Where(x =>
                x.Id == passkey.Id &&
                x.UserId == account.Id &&
                x.RevokedAt == null &&
                x.SignatureCounter == passkey.SignatureCounter)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(x => x.SignatureCounter, verifiedSignCount)
                    .SetProperty(x => x.BackupState, backupState)
                    .SetProperty(x => x.LastUsedAt, now),
                ct);

        if (updated != 1)
            return null;

        var session = await sessionCreation.CreateAsync(
            account.Id,
            userAgent,
            ct,
            isPersistent: ceremony.RememberMe);

        eventWriter.Add(
            account.Id,
            AccountSecurityEventType.PasskeyAuthenticationSucceeded,
            session.Id,
            session.UserAgent);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        return new AccountPasskeyAuthenticatedSession(account, session);
    }
}

using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Services.Passkeys;

public sealed class AccountPasskeyEnrollmentCompletionService(
    AppDbContext db,
    IFido2 fido2,
    IOptions<AccountPasskeyOptions> options,
    AccountSecurityEventWriter eventWriter,
    TimeProvider timeProvider)
{
    public async Task<AccountPasskey?> CompleteAsync(
        string userId,
        Guid sessionId,
        string securityStamp,
        Guid ceremonyId,
        string name,
        AuthenticatorAttestationRawResponse response,
        CancellationToken ct)
    {
        if (!options.Value.Enabled ||
            string.IsNullOrWhiteSpace(name) ||
            name.Trim().Length > 100)
            return null;

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM "AspNetUsers"
                 WHERE "Id" = {userId}
                 FOR UPDATE
                 """)
            .AsNoTracking()
            .ToListAsync(ct);

        var account = accounts.SingleOrDefault();

        if (account is null ||
            !account.IsActive ||
            !account.EmailConfirmed ||
            !string.Equals(
                account.SecurityStamp,
                securityStamp,
                StringComparison.Ordinal))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();

        var ceremony = await db.Set<AccountPasskeyCeremony>()
            .SingleOrDefaultAsync(
                x => x.Id == ceremonyId &&
                     x.UserId == userId &&
                     x.SessionId == sessionId &&
                     x.Purpose == AccountPasskeyCeremonyPurpose.Enrollment &&
                     x.SecurityStamp == securityStamp &&
                     x.ConsumedAt == null &&
                     x.ExpiresAt > now,
                ct);

        if (ceremony is null)
            return null;

        var consumed = await db.Set<AccountPasskeyCeremony>()
            .Where(x =>
                x.Id == ceremonyId &&
                x.UserId == userId &&
                x.SessionId == sessionId &&
                x.Purpose == AccountPasskeyCeremonyPurpose.Enrollment &&
                x.SecurityStamp == securityStamp &&
                x.ConsumedAt == null &&
                x.ExpiresAt > now)
            .ExecuteUpdateAsync(
                update => update.SetProperty(
                    x => x.ConsumedAt,
                    now),
                ct);

        if (consumed != 1)
            return null;

        var existingCount = await db.Set<AccountPasskey>()
            .CountAsync(
                x => x.UserId == userId && x.RevokedAt == null,
                ct);

        if (existingCount >= options.Value.MaximumPasskeysPerAccount)
            return null;

        string challengeHash;

        try
        {
            challengeHash =
                AccountPasskeyChallenge.HashFromOptions(
                    ceremony.OptionsJson);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        if (!string.Equals(
            challengeHash,
            ceremony.ChallengeHash,
            StringComparison.Ordinal))
            return null;

        var originalOptions =
            CredentialCreateOptions.FromJson(ceremony.OptionsJson);

        var credential = await fido2.MakeNewCredentialAsync(
            new MakeNewCredentialParams
            {
                AttestationResponse = response,
                OriginalOptions = originalOptions,
                IsCredentialIdUniqueToUserCallback =
                    async (args, token) =>
                        !await db.Set<AccountPasskey>()
                            .AnyAsync(
                                x => x.CredentialId == args.CredentialId,
                                token)
            },
            ct);

        // WebAuthn invariant: a backed-up credential must be backup eligible.
        if (credential.IsBackedUp && !credential.IsBackupEligible)
            return null;

        var entity = new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = credential.Id,
            PublicKey = credential.PublicKey,
            SignatureCounter = credential.SignCount,
            AaGuid = credential.AaGuid,
            Name = name.Trim(),
            Transports = JsonSerializer.Serialize(
                credential.Transports),
            BackupEligible = credential.IsBackupEligible,
            BackupState = credential.IsBackedUp,
            CreatedAt = now
        };

        db.Set<AccountPasskey>().Add(entity);


        eventWriter.Add(
            userId,
            AccountSecurityEventType.PasskeyRegistered);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return entity;
    }
}

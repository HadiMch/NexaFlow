using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Passkeys;

public sealed class AccountPasskeyDeactivationChallengeService(
    AppDbContext db,
    IFido2 fido2,
    IOptions<AccountPasskeyOptions> options,
    TimeProvider timeProvider)
{
    public async Task<(Guid CeremonyId, JsonElement PublicKey)?> BeginAsync(
        ApplicationUser user,
        Guid sessionId,
        string securityStamp,
        CancellationToken ct)
    {
        if (!options.Value.Enabled ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(securityStamp) ||
            !string.Equals(
                user.SecurityStamp,
                securityStamp,
                StringComparison.Ordinal))
        {
            return null;
        }

        await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
            db,
            timeProvider,
            ct);

        var existing = await db.Set<AccountPasskey>()
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.RevokedAt == null)
            .ToListAsync(ct);

        if (existing.Count == 0)
            return null;

        var allowed = existing
            .Select(item =>
                new PublicKeyCredentialDescriptor(item.CredentialId))
            .ToList();

        var publicKey = fido2.GetAssertionOptions(
            new GetAssertionOptionsParams
            {
                AllowedCredentials = allowed,
                UserVerification = UserVerificationRequirement.Required
            });

        var json = publicKey.ToJson();
        var now = timeProvider.GetUtcNow();

        var ceremony = new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = sessionId,
            Purpose = AccountPasskeyCeremonyPurpose.AccountDeactivation,
            OptionsJson = json,
            ChallengeHash =
                AccountPasskeyChallenge.HashFromOptions(json),
            SecurityStamp = securityStamp,
            CreatedAt = now,
            ExpiresAt = now.AddSeconds(
                options.Value.ChallengeLifetimeSeconds)
        };

        db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await db.SaveChangesAsync(ct);

        using var document = JsonDocument.Parse(json);

        return (
            ceremony.Id,
            document.RootElement.Clone());
    }
}

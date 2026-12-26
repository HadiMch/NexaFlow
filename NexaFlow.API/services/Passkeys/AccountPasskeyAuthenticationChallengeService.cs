using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Passkeys;

public sealed class AccountPasskeyAuthenticationChallengeService(
    AppDbContext db,
    IFido2 fido2,
    IOptions<AccountPasskeyOptions> options,
    TimeProvider timeProvider)
{
    public async Task<(Guid CeremonyId, JsonElement PublicKey)?> BeginAsync(
        CancellationToken ct, bool rememberMe = false)
    {
        if (!options.Value.Enabled)
            return null;

        await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
            db,
            timeProvider,
            ct);

        var allowed = Array.Empty<PublicKeyCredentialDescriptor>();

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
            Purpose = AccountPasskeyCeremonyPurpose.Authentication,
            RememberMe = rememberMe,
            OptionsJson = json,
            ChallengeHash =
                AccountPasskeyChallenge.HashFromOptions(json),
            CreatedAt = now,
            ExpiresAt = now.AddSeconds(
                options.Value.ChallengeLifetimeSeconds)
        };

        db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await db.SaveChangesAsync(ct);

        using var document = JsonDocument.Parse(json);

        return (ceremony.Id, document.RootElement.Clone());
    }
}

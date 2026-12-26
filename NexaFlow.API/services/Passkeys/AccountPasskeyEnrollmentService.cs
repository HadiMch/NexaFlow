using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Passkeys;

public sealed class AccountPasskeyEnrollmentService(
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
        if (!options.Value.Enabled)
            return null;

        await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
            db,
            timeProvider,
            ct);

        var existing = await db.Set<AccountPasskey>()
            .AsNoTracking()
            .Where(x => x.UserId == user.Id && x.RevokedAt == null)
            .ToListAsync(ct);

        if (existing.Count >= options.Value.MaximumPasskeysPerAccount)
            return null;

        var fidoUser = new Fido2User
        {
            Id = AccountPasskeyChallenge.CreateUserHandle(user.Id),
            Name = user.UserName ?? user.Email ?? user.Id,
            DisplayName = user.UserName ?? user.Email ?? user.Id
        };

        var excluded = existing
            .Select(x => new PublicKeyCredentialDescriptor(x.CredentialId))
            .ToList();

        var publicKey = fido2.RequestNewCredential(
            new RequestNewCredentialParams
            {
                User = fidoUser,
                ExcludeCredentials = excluded,
                AuthenticatorSelection = new AuthenticatorSelection
                {
                    ResidentKey = ResidentKeyRequirement.Required,
                    UserVerification = UserVerificationRequirement.Required
                },
                AttestationPreference = AttestationConveyancePreference.None,
                Extensions = new AuthenticationExtensionsClientInputs
                {
                    CredProps = true
                }
            });

        var optionsJson = publicKey.ToJson();
        var now = timeProvider.GetUtcNow();

        var ceremony = new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = sessionId,
            Purpose = AccountPasskeyCeremonyPurpose.Enrollment,
            OptionsJson = optionsJson,
            ChallengeHash =
                AccountPasskeyChallenge.HashFromOptions(optionsJson),
            SecurityStamp = securityStamp,
            CreatedAt = now,
            ExpiresAt = now.AddSeconds(
                options.Value.ChallengeLifetimeSeconds)
        };

        db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await db.SaveChangesAsync(ct);

        using var document = JsonDocument.Parse(optionsJson);

        return (ceremony.Id, document.RootElement.Clone());
    }
}

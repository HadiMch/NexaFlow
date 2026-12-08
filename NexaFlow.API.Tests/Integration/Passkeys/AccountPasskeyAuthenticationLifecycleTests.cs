using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyAuthenticationLifecycleTests
{
    private const string ValidOptions =
        """{"challenge":"AQID"}""";

    private static AccountPasskeyCeremony CreateCeremony(
        AccountPasskeyCeremonyPurpose purpose =
            AccountPasskeyCeremonyPurpose.Authentication,
        DateTimeOffset? expiresAt = null,
        DateTimeOffset? consumedAt = null,
        string? challengeHash = null)
    {
        return new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            Purpose = purpose,
            OptionsJson = ValidOptions,
            ChallengeHash = challengeHash ??
                AccountPasskeyChallenge.HashFromOptions(ValidOptions),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = expiresAt ?? DateTimeOffset.UtcNow.AddMinutes(5),
            ConsumedAt = consumedAt
        };
    }

    private static AccountPasskey CreatePasskey(
        string userId,
        byte[] credentialId,
        DateTimeOffset? revokedAt = null)
    {
        return new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = credentialId,
            PublicKey = [1, 2, 3, 4],
            SignatureCounter = 5,
            AaGuid = Guid.NewGuid(),
            Name = "Lifecycle test passkey",
            Transports = "[]",
            BackupEligible = false,
            BackupState = false,
            CreatedAt = DateTimeOffset.UtcNow,
            RevokedAt = revokedAt
        };
    }

    private static AuthenticatorAssertionRawResponse Response(byte[] rawId)
    {
        return new AuthenticatorAssertionRawResponse
        {
            RawId = rawId
        };
    }

    private static async Task<AccountPasskeyAuthenticatedSession?> CompleteAsync(
        AuthenticationTestFixture fixture,
        Guid ceremonyId,
        byte[]? credentialId = null)
    {
        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountPasskeyAuthenticationService>();

        return await service.CompleteAsync(
            ceremonyId,
            credentialId is null ? null! : Response(credentialId),
            "NexaFlow integration test",
            CancellationToken.None);
    }

    [Fact]
    public async Task Complete_RejectsEmptyCeremonyIdentifier()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        Assert.Null(await CompleteAsync(fixture, Guid.Empty));
    }

    [Fact]
    public async Task Complete_RejectsMissingCeremony()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        Assert.Null(await CompleteAsync(fixture, Guid.NewGuid()));
    }

    [Fact]
    public async Task Complete_RejectsEnrollmentPurposeCeremony()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony(
            AccountPasskeyCeremonyPurpose.Enrollment);

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(fixture, ceremony.Id));

        var stored = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.Null(stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsExpiredCeremony()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony(
            expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(fixture, ceremony.Id));

        var stored = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.Null(stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsPreviouslyConsumedCeremony()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony(
            consumedAt: DateTimeOffset.UtcNow.AddSeconds(-10));

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(fixture, ceremony.Id));
    }

    [Fact]
    public async Task Complete_RejectsTamperedChallengeHash()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony(
            challengeHash: Convert.ToHexString(
                System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(fixture, ceremony.Id));

        var stored = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.Null(stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsUnknownCredential()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony();

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(
            fixture,
            ceremony.Id,
            Guid.NewGuid().ToByteArray()));

        var stored = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.NotNull(stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsRevokedCredential()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-revoked");

        var credentialId = Guid.NewGuid().ToByteArray();

        var passkey = CreatePasskey(
            user.Id,
            credentialId,
            DateTimeOffset.UtcNow);

        var ceremony = CreateCeremony();

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        Assert.Null(await CompleteAsync(
            fixture,
            ceremony.Id,
            credentialId));
    }

    [Fact]
    public async Task Complete_RejectsInactiveAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-inactive");

        var credentialId = Guid.NewGuid().ToByteArray();

        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony();

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        await fixture.Db.Users
            .Where(x => x.Id == user.Id)
            .ExecuteUpdateAsync(update =>
                update.SetProperty(x => x.IsActive, false));

        Assert.Null(await CompleteAsync(
            fixture,
            ceremony.Id,
            credentialId));
    }

    [Fact]
    public async Task Complete_RejectsUnconfirmedAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-unconfirmed");

        var credentialId = Guid.NewGuid().ToByteArray();

        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony();

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        await fixture.Db.Users
            .Where(x => x.Id == user.Id)
            .ExecuteUpdateAsync(update =>
                update.SetProperty(x => x.EmailConfirmed, false));

        Assert.Null(await CompleteAsync(
            fixture,
            ceremony.Id,
            credentialId));
    }

    [Fact]
    public async Task Complete_ConcurrentSubmission_ConsumesCeremonyOnlyOnce()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremony = CreateCeremony();

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        var credentialId = Guid.NewGuid().ToByteArray();

        var results = await Task.WhenAll(
            CompleteAsync(fixture, ceremony.Id, credentialId),
            CompleteAsync(fixture, ceremony.Id, credentialId));

        Assert.All(results, Assert.Null);

        var stored = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.NotNull(stored.ConsumedAt);
    }
}
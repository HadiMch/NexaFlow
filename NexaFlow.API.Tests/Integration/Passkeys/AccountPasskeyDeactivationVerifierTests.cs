using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyDeactivationVerifierTests
{
    private const string OptionsJson =
        """{"challenge":"AQID","rpId":"localhost","allowCredentials":[],"userVerification":"required"}""";

    private sealed class TestVerifier(uint counter)
        : IAccountPasskeyAssertionVerifier
    {
        public int Calls { get; private set; }

        public Task<uint> VerifyAsync(
            AuthenticatorAssertionRawResponse response,
            AssertionOptions options,
            AccountPasskey passkey,
            byte[] expectedUserHandle,
            CancellationToken ct)
        {
            Calls++;
            Assert.Equal(
                AccountPasskeyChallenge.CreateUserHandle(passkey.UserId),
                expectedUserHandle);

            return Task.FromResult(counter);
        }
    }

    private sealed record Scenario(
        ApplicationUser User,
        AccountSession Session,
        AccountPasskey Passkey,
        AccountPasskeyCeremony Ceremony);

    private static AuthenticatorAssertionRawResponse CreateResponse(
        byte[] credentialId)
    {
        var authenticatorData = new byte[37];
        authenticatorData[32] = 0x01;

        return new AuthenticatorAssertionRawResponse
        {
            Id = Convert.ToBase64String(credentialId),
            RawId = credentialId,
            Response = new AuthenticatorAssertionRawResponse.AssertionResponse
            {
                ClientDataJson = [1, 2, 3],
                AuthenticatorData = authenticatorData,
                Signature = [4, 5, 6],
                UserHandle = null!
            }
        };
    }

    private static async Task<Scenario> SeedAsync(
        AuthenticationTestFixture fixture,
        string suffix)
    {
        var user = await fixture.CreateUserAsync(
            $"passkey-deactivation-{suffix}");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var credentialId = Guid.NewGuid().ToByteArray();
        var now = DateTimeOffset.UtcNow;

        var passkey = new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CredentialId = credentialId,
            PublicKey = [1, 2, 3, 4],
            SignatureCounter = 5,
            AaGuid = Guid.NewGuid(),
            Name = "Deactivation test passkey",
            Transports = "[]",
            BackupEligible = false,
            BackupState = false,
            CreatedAt = now
        };

        var ceremony = new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = session.Id,
            Purpose = AccountPasskeyCeremonyPurpose.AccountDeactivation,
            OptionsJson = OptionsJson,
            ChallengeHash =
                AccountPasskeyChallenge.HashFromOptions(OptionsJson),
            SecurityStamp = user.SecurityStamp,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(5)
        };

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        return new Scenario(user, session, passkey, ceremony);
    }

    private static async Task<bool> VerifyAsync(
        AuthenticationTestFixture fixture,
        Scenario scenario,
        TestVerifier verifier,
        Guid? sessionId = null,
        AccountPasskey? passkeyOverride = null)
    {
        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var account = await db.Users.SingleAsync(
            item => item.Id == scenario.User.Id);

        var passkey = passkeyOverride ??
            await db.Set<AccountPasskey>().SingleAsync(
                item => item.Id == scenario.Passkey.Id);

        var service = new AccountPasskeyDeactivationVerifier(
            db,
            verifier,
            scope.ServiceProvider.GetRequiredService<TimeProvider>());

        var result = await service.VerifyAsync(
            account,
            sessionId ?? scenario.Session.Id,
            scenario.Ceremony.Id,
            passkey,
            CreateResponse(scenario.Passkey.CredentialId),
            CancellationToken.None);

        await transaction.CommitAsync();

        return result;
    }

    [Fact]
    public async Task Verify_ValidAssertion_ConsumesCeremonyAndUpdatesCredential()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(fixture, "success");
        var verifier = new TestVerifier(6);

        Assert.True(await VerifyAsync(fixture, scenario, verifier));
        Assert.Equal(1, verifier.Calls);

        fixture.Db.ChangeTracker.Clear();

        var ceremony = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == scenario.Ceremony.Id);

        var passkey = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == scenario.Passkey.Id);

        Assert.NotNull(ceremony.ConsumedAt);
        Assert.Equal(6u, passkey.SignatureCounter);
        Assert.NotNull(passkey.LastUsedAt);
    }

    [Fact]
    public async Task Verify_WrongSession_RejectsAssertion()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(fixture, "wrong-session");
        var verifier = new TestVerifier(6);

        Assert.False(await VerifyAsync(
            fixture,
            scenario,
            verifier,
            Guid.NewGuid()));

        Assert.Equal(0, verifier.Calls);
    }

    [Fact]
    public async Task Verify_WrongAccountPasskey_RejectsAssertion()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(fixture, "wrong-account");

        var foreignPasskey = new AccountPasskey
        {
            Id = scenario.Passkey.Id,
            UserId = Guid.NewGuid().ToString(),
            CredentialId = scenario.Passkey.CredentialId,
            SignatureCounter = scenario.Passkey.SignatureCounter,
            RevokedAt = null
        };

        var verifier = new TestVerifier(6);

        Assert.False(await VerifyAsync(
            fixture,
            scenario,
            verifier,
            passkeyOverride: foreignPasskey));

        Assert.Equal(0, verifier.Calls);
    }

    [Fact]
    public async Task Verify_ExpiredChallenge_RejectsAssertion()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(fixture, "expired");

        await fixture.Db.Set<AccountPasskeyCeremony>()
            .Where(item => item.Id == scenario.Ceremony.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                item => item.ExpiresAt,
                DateTimeOffset.UtcNow.AddMinutes(-1)));

        var verifier = new TestVerifier(6);

        Assert.False(await VerifyAsync(fixture, scenario, verifier));
        Assert.Equal(0, verifier.Calls);
    }

    [Fact]
    public async Task Verify_ReplayedCeremony_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(fixture, "replay");
        var verifier = new TestVerifier(6);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var account = await db.Users.SingleAsync(
            item => item.Id == scenario.User.Id);

        var passkey = await db.Set<AccountPasskey>().SingleAsync(
            item => item.Id == scenario.Passkey.Id);

        var service = new AccountPasskeyDeactivationVerifier(
            db,
            verifier,
            scope.ServiceProvider.GetRequiredService<TimeProvider>());

        var first = await service.VerifyAsync(
            account,
            scenario.Session.Id,
            scenario.Ceremony.Id,
            passkey,
            CreateResponse(scenario.Passkey.CredentialId),
            CancellationToken.None);

        var second = await service.VerifyAsync(
            account,
            scenario.Session.Id,
            scenario.Ceremony.Id,
            passkey,
            CreateResponse(scenario.Passkey.CredentialId),
            CancellationToken.None);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(1, verifier.Calls);

        await transaction.CommitAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deactivation_WithPasskey_RequiresValidProof(
        bool validProof)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var scenario = await SeedAsync(
            fixture,
            validProof ? "service-success" : "service-rejection");

        using var scope = fixture.CreateIndependentScope();

        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();

        var verifier = new TestVerifier(6);

        var service = new
            NexaFlow.API.Services.Account.AccountDeactivationService(
                db,
                provider.GetRequiredService<
                    NexaFlow.API.Services.Mfa.AccountMfaTransaction>(),
                provider.GetRequiredService<
                    NexaFlow.API.Services.Mfa.AccountMfaAccountLock>(),
                provider.GetRequiredService<
                    NexaFlow.API.Services.Mfa.AccountMfaSessionEligibility>(),
                provider.GetRequiredService<
                    NexaFlow.API.Services.Mfa.AccountMfaReauthenticationService>(),
                provider,
                provider.GetRequiredService<
                    NexaFlow.API.Services.Mfa.AccountMfaRecoveryCodeConsumer>(),
                provider.GetRequiredService<
                    NexaFlow.API.Services.Account.AccountDeactivationOwnershipGuard>(),
                provider.GetRequiredService<
                    NexaFlow.API.Services.Account.AccountVerificationInvalidationService>(),
                new AccountPasskeyDeactivationVerifier(
                    db,
                    verifier,
                    provider.GetRequiredService<TimeProvider>()),
                provider.GetRequiredService<
                    Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>());

        var result = await service.DeactivateAsync(
            scenario.User.Id,
            scenario.Session.Id,
            scenario.User.SecurityStamp!,
            AuthenticationTestFixture.Password,
            null,
            false,
            CancellationToken.None,
            validProof
                ? scenario.Ceremony.Id
                : Guid.NewGuid(),
            CreateResponse(scenario.Passkey.CredentialId));

        Assert.Equal(
            validProof
                ? NexaFlow.API.Services.Account.AccountDeactivationStatus.Success
                : NexaFlow.API.Services.Account.AccountDeactivationStatus.InvalidSecondFactor,
            result);

        Assert.Equal(validProof ? 1 : 0, verifier.Calls);

        var account = await fixture.ReloadUserAsync(
            scenario.User.Id);

        Assert.Equal(!validProof, account.IsActive);

        var ceremony = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == scenario.Ceremony.Id);

        Assert.Equal(validProof, ceremony.ConsumedAt.HasValue);

        var passkey = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == scenario.Passkey.Id);

        Assert.Equal(
            validProof ? 6u : 5u,
            passkey.SignatureCounter);

        Assert.Equal(
            !validProof,
            await fixture.Db.AccountSessions.AnyAsync(item =>
                item.UserId == account.Id &&
                item.RevokedAt == null));

        Assert.Equal(
            validProof,
            await fixture.Db.AccountSecurityEvents.AnyAsync(item =>
                item.UserId == account.Id &&
                item.Type == AccountSecurityEventType.AccountDeactivated));
    }
}

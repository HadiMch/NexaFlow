using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyAuthenticationSuccessTests
{
    private const string OptionsJson =
        """{"challenge":"AQID","rpId":"localhost","allowCredentials":[],"userVerification":"required"}""";

    private sealed class TestVerifier(uint signCount)
        : IAccountPasskeyAssertionVerifier
    {
        public AccountPasskey? ReceivedPasskey { get; private set; }
        public byte[]? ReceivedUserHandle { get; private set; }
        public bool ShouldFail { get; set; }

        public Task<uint> VerifyAsync(
            AuthenticatorAssertionRawResponse response,
            AssertionOptions options,
            AccountPasskey passkey,
            byte[] expectedUserHandle,
            CancellationToken ct)
        {
            ReceivedPasskey = passkey;
            ReceivedUserHandle = expectedUserHandle;

            if (ShouldFail)
                throw new InvalidOperationException("Simulated verification failure.");

            return Task.FromResult(signCount);
        }
    }

    private sealed class BlockingCounterVerifier(bool block)
        : IAccountPasskeyAssertionVerifier
    {
        private readonly TaskCompletionSource entered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool HasEntered => entered.Task.IsCompleted;

        public Task WaitUntilEnteredAsync(CancellationToken ct) =>
            entered.Task.WaitAsync(ct);

        public void Release() => release.TrySetResult();

        public async Task<uint> VerifyAsync(
            AuthenticatorAssertionRawResponse response,
            AssertionOptions options,
            AccountPasskey passkey,
            byte[] expectedUserHandle,
            CancellationToken ct)
        {
            entered.TrySetResult();

            if (block)
                await release.Task.WaitAsync(ct);

            return checked(passkey.SignatureCounter + 1u);
        }
    }

    private sealed class CancellationVerifier
        : IAccountPasskeyAssertionVerifier
    {
        private readonly TaskCompletionSource entered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task WaitUntilEnteredAsync(CancellationToken ct) =>
            entered.Task.WaitAsync(ct);

        public async Task<uint> VerifyAsync(
            AuthenticatorAssertionRawResponse response,
            AssertionOptions options,
            AccountPasskey passkey,
            byte[] expectedUserHandle,
            CancellationToken ct)
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return passkey.SignatureCounter + 1u;
        }
    }
    private static AuthenticatorAssertionRawResponse CreateResponse(
        byte[] credentialId,
        byte flags)
    {
        var authenticatorData = new byte[37];
        authenticatorData[32] = flags;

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
    private static AccountPasskeyCeremony CreateCeremony(
        string userId)
    {
        return new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Purpose = AccountPasskeyCeremonyPurpose.Authentication,
            OptionsJson = OptionsJson,
            ChallengeHash =
                AccountPasskeyChallenge.HashFromOptions(OptionsJson),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };
    }

    private static AccountPasskey CreatePasskey(
        string userId,
        byte[] credentialId,
        bool backupEligible = false)
    {
        return new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = credentialId,
            PublicKey = [1, 2, 3, 4],
            SignatureCounter = 5,
            AaGuid = Guid.NewGuid(),
            Name = "Successful authentication device",
            Transports = "[]",
            BackupEligible = backupEligible,
            BackupState = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static AccountPasskeyAuthenticationService CreateService(
        IServiceProvider provider,
        AppDbContext db,
        IAccountPasskeyAssertionVerifier verifier)
    {
        return new AccountPasskeyAuthenticationService(
            db,
            verifier,
            provider.GetRequiredService<AccountSessionCreationService>(),
            provider.GetRequiredService<AccountSecurityEventWriter>(),
            provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public async Task PasswordReset_PreservesExistingPasskey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-password-recovery");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        var originalStamp = user.SecurityStamp;

        var (request, token) = await
            NexaFlow.API.Tests.Integration.Account
                .PasswordResetTransactionTestHelper
                .CreatePersistedRequestAsync(fixture, user);

        var dto = NexaFlow.API.Tests.Integration.Account
            .PasswordResetTransactionTestHelper
            .CreateDto(request.Id, token);

        var reset = await NexaFlow.API.Tests.Integration.Account
            .PasswordResetTransactionTestHelper
            .ConfirmAsync(fixture, dto);

        Assert.True(reset.Succeeded);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalStamp, account.SecurityStamp);
        Assert.True(account.IsActive);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Null(stored.RevokedAt);
        Assert.Equal(passkey.CredentialId, stored.CredentialId);
        Assert.Equal(passkey.PublicKey, stored.PublicKey);
        Assert.Equal(5u, stored.SignatureCounter);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            x => x.UserId == user.Id && x.RevokedAt == null));

        var ceremony = CreateCeremony(user.Id);

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = CreateService(
            scope.ServiceProvider, db, new TestVerifier(6));

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x01),
            "Passkey password recovery test",
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Account.Id);
        Assert.Equal(user.Id, result.Session.UserId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Complete_ValidAssertion_UpdatesCredentialAndCreatesSession(
        bool rememberMe)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-success");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony(user.Id);
        ceremony.RememberMe = rememberMe;

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        var verifier = new TestVerifier(6);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x01),
            "NexaFlow Passkey Integration Test",
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Account.Id);
        Assert.Equal(user.Id, result.Session.UserId);

        Assert.NotNull(verifier.ReceivedPasskey);
        Assert.Equal(passkey.Id, verifier.ReceivedPasskey.Id);

        Assert.Equal(
            AccountPasskeyChallenge.CreateUserHandle(user.Id),
            verifier.ReceivedUserHandle);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(6u, stored.SignatureCounter);
        Assert.False(stored.BackupState);
        Assert.NotNull(stored.LastUsedAt);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(x => x.Id == result.Session.Id);

        Assert.Equal(
            "NexaFlow Passkey Integration Test",
            session.UserAgent);

        var securityEvent = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded);

        Assert.Equal(session.Id, securityEvent.SessionId);
        Assert.Equal(rememberMe, session.IsPersistent);
        Assert.Equal(rememberMe, result.Session.IsPersistent);

        Assert.Equal(
            AccountSessionAuthentication.GetLifetime(rememberMe),
            session.ExpiresAt - session.CreatedAt);
    }

    [Fact]
    public async Task Complete_BackupEligibleCredential_UpdatesBackupState()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-backup");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId, true);
        var ceremony = CreateCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        var verifier = new TestVerifier(7);

        using var scope = fixture.CreateIndependentScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x19),
            "Backup eligible test",
            CancellationToken.None);

        Assert.NotNull(result);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.True(stored.BackupEligible);
        Assert.True(stored.BackupState);
        Assert.Equal(7u, stored.SignatureCounter);
    }

    [Fact]
    public async Task Complete_ReplayedCounter_DoesNotCreateSession()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-counter-replay");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        var verifier = new TestVerifier(5);

        using var scope = fixture.CreateIndependentScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x01),
            "Counter replay test",
            CancellationToken.None);

        Assert.Null(result);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(x => x.UserId == user.Id));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(5u, stored.SignatureCounter);
        Assert.Null(stored.LastUsedAt);
    }

    [Fact]
    public async Task Complete_InvalidBackupFlags_DoesNotCreateSession()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-invalid-backup");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        var verifier = new TestVerifier(6);

        using var scope = fixture.CreateIndependentScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x11),
            "Invalid backup test",
            CancellationToken.None);

        Assert.Null(result);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(x => x.UserId == user.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Complete_VerificationFailure_RollsBackAuthenticationChanges(
        bool rememberMe)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-verification-failure");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony(user.Id);
        ceremony.RememberMe = rememberMe;

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        var verifier = new TestVerifier(6)
        {
            ShouldFail = true
        };

        using var scope = fixture.CreateIndependentScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CompleteAsync(
                ceremony.Id,
                CreateResponse(credentialId, 0x01),
                "Verification failure test",
                CancellationToken.None));

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(x => x.UserId == user.Id));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(5u, stored.SignatureCounter);
        Assert.Null(stored.LastUsedAt);
    }

    [Fact]
    public async Task Complete_ConcurrentAssertions_SerializesAndAdvancesSignatureCounter()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-concurrent-assertions");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var firstCeremony = CreateCeremony(user.Id);
        var secondCeremony = CreateCeremony(user.Id);

        firstCeremony.RememberMe = false;
        secondCeremony.RememberMe = true;

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().AddRange(
            firstCeremony,
            secondCeremony);

        await fixture.Db.SaveChangesAsync();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var firstVerifier = new BlockingCounterVerifier(block: true);
        var secondVerifier = new BlockingCounterVerifier(block: false);

        var firstService = CreateService(
            firstScope.ServiceProvider, firstDb, firstVerifier);

        var secondService = CreateService(
            secondScope.ServiceProvider, secondDb, secondVerifier);

        var firstTask = firstService.CompleteAsync(
            firstCeremony.Id,
            CreateResponse(credentialId, 0x01),
            "Concurrent passkey authentication 1",
            timeout.Token);

        await firstVerifier.WaitUntilEnteredAsync(timeout.Token);

        fixture.PasskeyRevocationConcurrency.ArmAuthenticationLockAttempt();

        var secondTask = secondService.CompleteAsync(
            secondCeremony.Id,
            CreateResponse(credentialId, 0x01),
            "Concurrent passkey authentication 2",
            timeout.Token);

        bool secondEnteredBeforeRelease;

        try
        {
            await fixture.PasskeyRevocationConcurrency
                .WaitForAuthenticationLockAttemptAsync(timeout.Token);

            var secondEntered = secondVerifier.WaitUntilEnteredAsync(timeout.Token);

            secondEnteredBeforeRelease =
                await Task.WhenAny(
                    secondEntered,
                    Task.Delay(200, timeout.Token)) == secondEntered;
        }
        finally
        {
            firstVerifier.Release();
        }

        var firstResult = await firstTask.WaitAsync(timeout.Token);
        var secondResult = await secondTask.WaitAsync(timeout.Token);

        Assert.False(secondEnteredBeforeRelease);
        Assert.NotNull(firstResult);
        Assert.NotNull(secondResult);

        Assert.False(firstResult.Session.IsPersistent);
        Assert.True(secondResult.Session.IsPersistent);

        Assert.Equal(
            AccountSessionAuthentication.Lifetime,
            firstResult.Session.ExpiresAt - firstResult.Session.CreatedAt);

        Assert.Equal(
            AccountSessionAuthentication.PersistentLifetime,
            secondResult.Session.ExpiresAt - secondResult.Session.CreatedAt);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(7u, stored.SignatureCounter);
        Assert.NotNull(stored.LastUsedAt);

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, sessions.Count);
        Assert.Single(sessions, x => x.IsPersistent);
        Assert.Single(sessions, x => !x.IsPersistent);

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded)
            .ToListAsync();

        Assert.Equal(2, events.Count);
    }

    [Fact]
    public async Task Complete_CancellationDuringVerification_RollsBackAuthentication()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-auth-cancellation");

        var credentialId = Guid.NewGuid().ToByteArray();
        var passkey = CreatePasskey(user.Id, credentialId);
        var ceremony = CreateCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var verifier = new CancellationVerifier();

        var service = CreateService(scope.ServiceProvider, db, verifier);

        using var cancellation =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var authenticationTask = service.CompleteAsync(
            ceremony.Id,
            CreateResponse(credentialId, 0x01),
            "Passkey cancellation test",
            cancellation.Token);

        await verifier.WaitUntilEnteredAsync(cancellation.Token);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => authenticationTask);

        fixture.Db.ChangeTracker.Clear();

        var storedCeremony = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.NotNull(storedCeremony.ConsumedAt);

        var storedPasskey = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(5u, storedPasskey.SignatureCounter);
        Assert.Null(storedPasskey.LastUsedAt);

        Assert.Empty(await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .ToListAsync());

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded)
            .ToListAsync());
    }
}
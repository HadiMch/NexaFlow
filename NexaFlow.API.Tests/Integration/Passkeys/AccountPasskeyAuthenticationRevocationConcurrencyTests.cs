using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

using Fido2NetLib;
using Fido2NetLib.Objects;
using NexaFlow.API.Data;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Services.Sessions;
namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyAuthenticationRevocationConcurrencyTests
{
    private static AccountPasskey CreatePasskey(string userId)
    {
        return new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = Guid.NewGuid().ToByteArray(),
            PublicKey = [1, 2, 3, 4],
            SignatureCounter = 5,
            AaGuid = Guid.NewGuid(),
            Name = "Concurrency test device",
            Transports = "[]",
            BackupEligible = false,
            BackupState = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static async Task<bool> RevokeAsync(
        AuthenticationTestFixture fixture,
        string userId,
        Guid passkeyId)
    {
        using var scope = fixture.CreateIndependentScope();

        return await scope.ServiceProvider
            .GetRequiredService<AccountPasskeyManagementService>()
            .RevokeAsync(userId, passkeyId, CancellationToken.None);
    }

    [Fact]
    public async Task AuthenticationLock_SerializesConcurrentRevocation()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-auth-revocation-race");

        var passkey = CreatePasskey(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        using var lockScope = fixture.CreateIndependentScope();

        var lockDb = lockScope.ServiceProvider
            .GetRequiredService<NexaFlow.API.Data.AppDbContext>();

        await using var transaction =
            await lockDb.Database.BeginTransactionAsync();

        var locked = await AccountPasskeyCredentialLock.LockActiveAsync(
            lockDb,
            passkey.CredentialId,
            CancellationToken.None);

        Assert.NotNull(locked);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        fixture.PasskeyRevocationConcurrency.Arm();

        var revokeTask = RevokeAsync(
            fixture,
            user.Id,
            passkey.Id);

        await fixture.PasskeyRevocationConcurrency
            .WaitForAttemptAsync(timeout.Token);

        await Task.Delay(100, timeout.Token);

        Assert.False(revokeTask.IsCompleted);

        await transaction.CommitAsync(timeout.Token);

        Assert.True(await revokeTask);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.NotNull(stored.RevokedAt);
        Assert.Null(lockDb.Database.CurrentTransaction);
    }

    [Fact]
    public async Task RevocationWinningFirst_PreventsCredentialLock()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-revocation-first");

        var passkey = CreatePasskey(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.True(await RevokeAsync(
            fixture,
            user.Id,
            passkey.Id));

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<NexaFlow.API.Data.AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var locked = await AccountPasskeyCredentialLock.LockActiveAsync(
            db,
            passkey.CredentialId,
            CancellationToken.None);

        Assert.Null(locked);

        await transaction.CommitAsync();
    }

    private const string AuthenticationOptionsJson =
        """{"challenge":"AQID","rpId":"localhost","allowCredentials":[],"userVerification":"required"}""";

    private sealed class BlockingVerifier : IAccountPasskeyAssertionVerifier
    {
        private readonly TaskCompletionSource entered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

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
            await release.Task.WaitAsync(ct);
            return 6;
        }
    }

    private sealed class CountingVerifier : IAccountPasskeyAssertionVerifier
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
            return Task.FromResult(6u);
        }
    }

    private static AccountPasskeyCeremony CreateAuthenticationCeremony(
        string userId)
    {
        return new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Purpose = AccountPasskeyCeremonyPurpose.Authentication,
            OptionsJson = AuthenticationOptionsJson,
            ChallengeHash = AccountPasskeyChallenge.HashFromOptions(
                AuthenticationOptionsJson),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };
    }

    private static AuthenticatorAssertionRawResponse CreateAssertionResponse(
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

    private static AccountPasskeyAuthenticationService CreateAuthenticationService(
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

    // STEP 2661 — Full authentication-first race.

    [Fact]
    public async Task CompleteAsync_AuthenticationHoldsCredentialLock_RevocationWaits()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-full-auth-revocation-race");

        var passkey = CreatePasskey(user.Id);
        var ceremony = CreateAuthenticationCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var verifier = new BlockingVerifier();

        var service = CreateAuthenticationService(
            scope.ServiceProvider,
            db,
            verifier);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var authenticationTask = service.CompleteAsync(
            ceremony.Id,
            CreateAssertionResponse(passkey.CredentialId),
            "NexaFlow concurrency integration test",
            timeout.Token);

        Task<bool>? revocationTask = null;
        var revocationCompletedBeforeRelease = false;

        try
        {
            // Authentication must reach verification while holding the row lock.
            await verifier.WaitUntilEnteredAsync(timeout.Token);

            fixture.PasskeyRevocationConcurrency.Arm();

            revocationTask = RevokeAsync(
                fixture,
                user.Id,
                passkey.Id);

            // Confirm revocation has attempted its database update.
            await fixture.PasskeyRevocationConcurrency
                .WaitForAttemptAsync(timeout.Token);

            // Give the competing UPDATE a bounded opportunity to finish.
            revocationCompletedBeforeRelease =
                await Task.WhenAny(
                    revocationTask,
                    Task.Delay(150, timeout.Token)) == revocationTask;
        }
        finally
        {
            // Never leave the verifier blocked when a test assertion fails.
            verifier.Release();
        }

        var authenticated =
            await authenticationTask.WaitAsync(timeout.Token);

        Assert.NotNull(revocationTask);

        var revoked = await revocationTask.WaitAsync(timeout.Token);

        Assert.False(revocationCompletedBeforeRelease);
        Assert.NotNull(authenticated);
        Assert.Equal(user.Id, authenticated.Account.Id);
        Assert.True(revoked);

        // STEP 2662 — Verify final persisted state.

        fixture.Db.ChangeTracker.Clear();

        var storedPasskey = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal(6u, storedPasskey.SignatureCounter);
        Assert.NotNull(storedPasskey.LastUsedAt);
        Assert.NotNull(storedPasskey.RevokedAt);

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        Assert.Single(sessions);

        var successEvents = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded)
            .ToListAsync();

        var revokedEvents = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyRevoked)
            .ToListAsync();

        Assert.Single(successEvents);
        Assert.Single(revokedEvents);
    }

    // STEP 2663 — Full revocation-first race.

    [Fact]
    public async Task CompleteAsync_RevocationWinsFirst_DoesNotCreateSession()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-full-revocation-first");

        var passkey = CreatePasskey(user.Id);
        var ceremony = CreateAuthenticationCeremony(user.Id);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);

        await fixture.Db.SaveChangesAsync();

        // Revocation commits before authentication starts.
        Assert.True(await RevokeAsync(
            fixture,
            user.Id,
            passkey.Id));

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var verifier = new CountingVerifier();

        var service = CreateAuthenticationService(
            scope.ServiceProvider,
            db,
            verifier);

        var result = await service.CompleteAsync(
            ceremony.Id,
            CreateAssertionResponse(passkey.CredentialId),
            "NexaFlow revoked credential test",
            CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, verifier.Calls);

        // STEP 2664 — Verify no authentication side effects.

        fixture.Db.ChangeTracker.Clear();

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        var successEvents = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyAuthenticationSucceeded)
            .ToListAsync();

        var revokedEvents = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x =>
                x.UserId == user.Id &&
                x.Type == AccountSecurityEventType.PasskeyRevoked)
            .ToListAsync();

        Assert.Empty(sessions);
        Assert.Empty(successEvents);
        Assert.Single(revokedEvents);

        var storedCeremony = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        Assert.NotNull(storedCeremony.ConsumedAt);
    }
}
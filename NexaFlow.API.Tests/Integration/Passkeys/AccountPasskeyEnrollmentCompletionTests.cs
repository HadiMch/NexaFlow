using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyEnrollmentCompletionTests
{
    private const string ValidOptions = """{"challenge":"AQID"}""";

    private static async Task<(AccountPasskey? Result, AccountPasskeyCeremony Stored)>
        ExecuteAsync(
            AuthenticationTestFixture fixture,
            ApplicationUser owner,
            ApplicationUser caller,
            Guid ceremonySessionId,
            Guid callerSessionId,
            string ceremonySecurityStamp,
            string callerSecurityStamp,
            AccountPasskeyCeremonyPurpose purpose =
                AccountPasskeyCeremonyPurpose.Enrollment,
            DateTimeOffset? expiresAt = null,
            DateTimeOffset? consumedAt = null,
            string? optionsJson = null,
            string? challengeHash = null)
    {
        optionsJson ??= ValidOptions;

        var ceremony = new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            UserId = owner.Id,
            SessionId = ceremonySessionId,
            Purpose = purpose,
            OptionsJson = optionsJson,
            ChallengeHash = challengeHash ??
                AccountPasskeyChallenge.HashFromOptions(optionsJson),
            SecurityStamp = ceremonySecurityStamp,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = expiresAt ??
                DateTimeOffset.UtcNow.AddMinutes(5),
            ConsumedAt = consumedAt
        };

        fixture.Db.Set<AccountPasskeyCeremony>().Add(ceremony);
        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountPasskeyEnrollmentCompletionService>();

        var result = await service.CompleteAsync(
            caller.Id,
            callerSessionId,
            callerSecurityStamp,
            ceremony.Id,
            "Test passkey",
            null!,
            CancellationToken.None);

        var stored = await fixture.Db
            .Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremony.Id);

        return (result, stored);
    }

    [Fact]
    public async Task Complete_RejectsCeremonyOwnedByAnotherAccount()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-enrollment-owner");
        var attacker = await fixture.CreateUserAsync("passkey-enrollment-attacker");
        var sessionId = Guid.NewGuid();

        var result = await ExecuteAsync(
            fixture, owner, attacker,
            sessionId, sessionId,
            owner.SecurityStamp!,
            attacker.SecurityStamp!);

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsCeremonyFromAnotherSession()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-session");

        var result = await ExecuteAsync(
            fixture, user, user,
            Guid.NewGuid(), Guid.NewGuid(),
            user.SecurityStamp!,
            user.SecurityStamp!);

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsChangedSecurityStamp()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-stamp");

        var result = await ExecuteAsync(
            fixture, user, user,
            Guid.NewGuid(), Guid.NewGuid(),
            "previous-security-stamp",
            user.SecurityStamp!);

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsExpiredCeremony()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-expired");
        var sessionId = Guid.NewGuid();

        var result = await ExecuteAsync(
            fixture, user, user,
            sessionId, sessionId,
            user.SecurityStamp!,
            user.SecurityStamp!,
            expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsPreviouslyConsumedCeremony()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-consumed");
        var sessionId = Guid.NewGuid();

        var result = await ExecuteAsync(
            fixture, user, user,
            sessionId, sessionId,
            user.SecurityStamp!,
            user.SecurityStamp!,
            consumedAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Null(result.Result);
        Assert.NotNull(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsAuthenticationPurposeCeremony()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-purpose");
        var sessionId = Guid.NewGuid();

        var result = await ExecuteAsync(
            fixture, user, user,
            sessionId, sessionId,
            user.SecurityStamp!,
            user.SecurityStamp!,
            purpose: AccountPasskeyCeremonyPurpose.Authentication);

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsTamperedChallengeOptions()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-tampered-options");
        var sessionId = Guid.NewGuid();

        var originalHash =
            AccountPasskeyChallenge.HashFromOptions(ValidOptions);

        const string tamperedOptions =
            """{"challenge":"BAUG"}""";

        var result = await ExecuteAsync(
            fixture, user, user,
            sessionId, sessionId,
            user.SecurityStamp!,
            user.SecurityStamp!,
            optionsJson: tamperedOptions,
            challengeHash: originalHash);

        Assert.Null(result.Result);

        // A rejected attempt must not be reusable.
        Assert.Null(result.Stored.ConsumedAt);
    }

    [Fact]
    public async Task Complete_RejectsTamperedStoredChallengeHash()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-enrollment-tampered-hash");
        var sessionId = Guid.NewGuid();

        var result = await ExecuteAsync(
            fixture, user, user,
            sessionId, sessionId,
            user.SecurityStamp!,
            user.SecurityStamp!,
            challengeHash: new string('0', 64));

        Assert.Null(result.Result);
        Assert.Null(result.Stored.ConsumedAt);
    }
}
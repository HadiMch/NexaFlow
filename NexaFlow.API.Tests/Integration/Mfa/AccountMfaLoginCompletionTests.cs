using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaLoginCompletionTests
{
    [Fact]
    public async Task RecoveryLogin_ConsumesChallengeAndRecoveryCode()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-recovery-login");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var result = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);

        Assert.NotNull(result.Value);

        var storedChallenge = await fixture.Db.AccountMfaChallenges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(storedChallenge.ConsumedAt);

        Assert.True(
            AccountMfaChallengeTokenService.TryHash(
                challenge.ChallengeToken, out var hash));

        Assert.Equal(hash, storedChallenge.TokenHash);

        Assert.Equal(1,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt != null));

        Assert.Equal(1,
            await fixture.Db.AccountSessions.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.RevokedAt == null));
    }

    [Fact]
    public async Task ConsumedChallenge_CannotBeReplayed()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-challenge-replay");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var first = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        var replay = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[1]);

        Assert.Equal(AccountMfaOperationStatus.Success,
            first.Status);

        Assert.Equal(AccountMfaOperationStatus.InvalidChallenge,
            replay.Status);

        Assert.Null(replay.Value);

        Assert.Equal(1,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt != null));
    }

    [Fact]
    public async Task RecoveryCode_CannotBeUsedWithSecondChallenge()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-recovery-replay");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var first = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var second = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var accepted = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            first.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        var rejected = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            second.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(AccountMfaOperationStatus.Success,
            accepted.Status);

        Assert.Equal(AccountMfaOperationStatus.InvalidCode,
            rejected.Status);

        Assert.Null(rejected.Value);
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaLoginRollbackTests
{
    [Fact]
    public async Task AuditFailure_RestoresChallengeAndRecoveryCode()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-login-rollback");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        fixture.SecurityEventFailure.FailNextWrite();

        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => AccountMfaTestHelper.CompleteAsync(
                    fixture,
                    challenge.ChallengeToken,
                    enrollment.RecoveryCodes[0]));
        }
        finally
        {
            fixture.SecurityEventFailure.Reset();
        }

        var stored = await fixture.Db.AccountMfaChallenges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            10,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        var retry = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            retry.Status);
    }
}

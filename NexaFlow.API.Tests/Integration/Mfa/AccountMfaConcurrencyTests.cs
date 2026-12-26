using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRecoveryRedemption_OnlyOneSucceeds()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-concurrent");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var first = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var second = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var code = enrollment.RecoveryCodes[0];

        var results = await Task.WhenAll(
            AccountMfaTestHelper.CompleteAsync(
                fixture, first.ChallengeToken, code),
            AccountMfaTestHelper.CompleteAsync(
                fixture, second.ChallengeToken, code));

        Assert.Single(results, item =>
            item.Status == AccountMfaOperationStatus.Success);

        Assert.Single(results, item =>
            item.Status == AccountMfaOperationStatus.InvalidCode);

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
}

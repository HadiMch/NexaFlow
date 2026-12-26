using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaAccountLockTests
{
    [Fact]
    public async Task Confirmation_LocksOnlyRequestedAccount_WhenMultipleAccountsExist()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var target = await fixture.CreateUserAsync("mfa-lock-target");
        var unrelated = await fixture.CreateUserAsync("mfa-lock-unrelated");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, target);

        var result = await AccountMfaTestHelper.EnableAsync(
            fixture, target, session);

        Assert.Equal(10, result.RecoveryCodes.Count);

        var refreshedTarget = await fixture.ReloadUserAsync(target.Id);
        var refreshedUnrelated = await fixture.ReloadUserAsync(unrelated.Id);

        Assert.True(refreshedTarget.TwoFactorEnabled);
        Assert.False(refreshedUnrelated.TwoFactorEnabled);
    }
}

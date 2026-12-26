using NexaFlow.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaDisableTests
{
    [Fact]
    public async Task Disable_RemovesAuthenticatorAndRecoveryCodes()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-disable");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper.IssueChallengeAsync(
            fixture, user.Id);

        var login = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.NotNull(login.Value);

        var account = await fixture.ReloadUserAsync(user.Id);

        var stamp = account.SecurityStamp;

        var outstanding = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountMfaManagementService>()
            .ExecuteAsync(
                account.Id,
                login.Value.Session.Id,
                account.SecurityStamp!,
                AuthenticationTestFixture.Password,
                enrollment.RecoveryCodes[1],
                true,
                AccountMfaManagementAction.Disable,
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);
        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type == AccountSecurityEventType.MfaDisabled));
        await AccountMfaNotificationAssertions.AssertCreatedAsync(
            fixture,
            user.Id,
            user.Email!,
            AccountSecurityEventType.MfaDisabled,
            AccountSecurityNotificationType.MfaDisabled);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.False(account.TwoFactorEnabled);
        Assert.NotEqual(stamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountMfaAuthenticators
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.AccountMfaRecoveryCodes
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        var replay = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            outstanding.ChallengeToken,
            enrollment.RecoveryCodes[2]);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidChallenge,
            replay.Status);
    }
}

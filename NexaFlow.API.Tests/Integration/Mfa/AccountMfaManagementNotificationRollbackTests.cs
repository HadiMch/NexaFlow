using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaManagementNotificationRollbackTests
{
    [Theory]
    [InlineData(AccountMfaManagementAction.Disable)]
    [InlineData(AccountMfaManagementAction.RegenerateRecoveryCodes)]
    public async Task NotificationFailure_RollsBackManagementOperation(
        AccountMfaManagementAction action)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-notification-management-rollback");

        var initialSession = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, initialSession);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var login = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.NotNull(login.Value);

        var account = await fixture.ReloadUserAsync(user.Id);
        var originalStamp = account.SecurityStamp;

        var originalHashes =
            await fixture.Db.AccountMfaRecoveryCodes
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .Select(item => item.CodeHash)
                .OrderBy(item => item)
                .ToListAsync();

        fixture.NotificationFailure.Arm(user.Id);

        try
        {
            using var scope = fixture.CreateIndependentScope();

            var service = scope.ServiceProvider
                .GetRequiredService<AccountMfaManagementService>();

            await Assert.ThrowsAsync<DbUpdateException>(
                () => service.ExecuteAsync(
                    user.Id,
                    login.Value.Session.Id,
                    originalStamp!,
                    AuthenticationTestFixture.Password,
                    enrollment.RecoveryCodes[1],
                    true,
                    action,
                    CancellationToken.None));
        }
        finally
        {
            fixture.NotificationFailure.Disarm();
        }

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.TwoFactorEnabled);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Db.AccountMfaAuthenticators
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.EnabledAt != null));

        var restoredHashes =
            await fixture.Db.AccountMfaRecoveryCodes
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .Select(item => item.CodeHash)
                .OrderBy(item => item)
                .ToListAsync();

        Assert.Equal(originalHashes, restoredHashes);

        Assert.Equal(
            9,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        Assert.True(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.Id == login.Value.Session.Id &&
                item.RevokedAt == null));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                (item.Type == AccountSecurityEventType.MfaDisabled ||
                 item.Type ==
                    AccountSecurityEventType.MfaRecoveryCodesRegenerated)));

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.UserId == user.Id &&
                (item.Type ==
                    AccountSecurityNotificationType.MfaDisabled ||
                 item.Type ==
                    AccountSecurityNotificationType.MfaRecoveryCodesRegenerated)));
    }
}

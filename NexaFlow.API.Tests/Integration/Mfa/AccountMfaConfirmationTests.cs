using NexaFlow.API.Models;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaConfirmationTests
{
    [Fact]
    public async Task Confirmation_EnablesMfaAndRevokesExistingSessions()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-confirm");

        var originalStamp = user.SecurityStamp;

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var result = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.TwoFactorEnabled);

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type == AccountSecurityEventType.MfaEnabled));
        await AccountMfaNotificationAssertions.AssertCreatedAsync(
            fixture,
            user.Id,
            user.Email!,
            AccountSecurityEventType.MfaEnabled,
            AccountSecurityNotificationType.MfaEnabled);
        Assert.NotEqual(originalStamp, account.SecurityStamp);

        var authenticator =
            await fixture.Db.AccountMfaAuthenticators
                .AsNoTracking()
                .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(authenticator.EnabledAt);
        Assert.NotNull(authenticator.LastAcceptedTimeStep);

        Assert.Equal(10, result.RecoveryCodes.Count);
        Assert.Equal(10, result.RecoveryCodes.Distinct().Count());

        var storedCodes = await fixture.Db.AccountMfaRecoveryCodes
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(10, storedCodes.Count);

        foreach (var code in result.RecoveryCodes)
        {
            Assert.Contains(storedCodes, item =>
                item.CodeHash ==
                    AccountMfaRecoveryCodeService.Hash(code));
        }

        Assert.All(storedCodes,
            item => Assert.Null(item.ConsumedAt));

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, sessions.Count);

        Assert.All(sessions,
            item => Assert.NotNull(item.RevokedAt));
    }
}

using NexaFlow.API.Models;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaLockoutTests
{
    [Fact]
    public async Task ReissuingChallenge_DoesNotResetFailedAttempts()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-attempt-limit");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var invalidCode = "invalid-recovery-code";

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var result = await AccountMfaTestHelper.CompleteAsync(
                fixture,
                challenge.ChallengeToken,
                invalidCode);

            Assert.Equal(
                AccountMfaOperationStatus.InvalidCode,
                result.Status);
        }

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(4, account.AccessFailedCount);

        var second = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(4, account.AccessFailedCount);

        var fifth = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            second.ChallengeToken,
            invalidCode);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidCode,
            fifth.Status);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(await fixture.Users.IsLockedOutAsync(account));

        var blocked = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.LockedOut,
            blocked.Status);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type == AccountSecurityEventType.AccountLocked));

        var lockoutEvent = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked);

        Assert.NotNull(lockoutEvent.LockoutEnd);

        Assert.Equal(
            (await fixture.ReloadUserAsync(user.Id)).LockoutEnd,
            lockoutEvent.LockoutEnd);
    }
}

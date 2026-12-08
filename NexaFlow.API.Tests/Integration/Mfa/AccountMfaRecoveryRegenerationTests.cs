using NexaFlow.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaRecoveryRegenerationTests
{
    [Fact]
    public async Task Regeneration_InvalidatesAllPreviousRecoveryCodes()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-regenerate");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var login = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.NotNull(login.Value);

        var account = await fixture.ReloadUserAsync(user.Id);

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountMfaManagementService>()
            .ExecuteAsync(
                user.Id,
                login.Value.Session.Id,
                account.SecurityStamp!,
                AuthenticationTestFixture.Password,
                enrollment.RecoveryCodes[1],
                true,
                AccountMfaManagementAction.RegenerateRecoveryCodes,
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);
        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type == AccountSecurityEventType.MfaRecoveryCodesRegenerated));
        await AccountMfaNotificationAssertions.AssertCreatedAsync(
            fixture,
            user.Id,
            user.Email!,
            AccountSecurityEventType.MfaRecoveryCodesRegenerated,
            AccountSecurityNotificationType.MfaRecoveryCodesRegenerated);

        Assert.NotNull(result.Value);
        Assert.Equal(10, result.Value.RecoveryCodes.Count);

        Assert.Empty(
            enrollment.RecoveryCodes.Intersect(
                result.Value.RecoveryCodes));

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.TwoFactorEnabled);

        Assert.Equal(10,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        var freshChallenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var oldCode = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            freshChallenge.ChallengeToken,
            enrollment.RecoveryCodes[2]);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidCode,
            oldCode.Status);

        var newCode = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            freshChallenge.ChallengeToken,
            result.Value.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            newCode.Status);
    }
}

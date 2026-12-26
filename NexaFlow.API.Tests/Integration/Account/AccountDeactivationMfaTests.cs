using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountDeactivationMfaTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Deactivation_RequiresValidSecondFactor(
        bool validCode)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "deactivation-mfa");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper
            .EnableAsync(fixture, user, session);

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
            .GetRequiredService<AccountDeactivationService>()
            .DeactivateAsync(
                user.Id,
                login.Value.Session.Id,
                account.SecurityStamp!,
                AuthenticationTestFixture.Password,
                validCode
                    ? enrollment.RecoveryCodes[1]
                    : "invalid-code",
                true,
                CancellationToken.None);

        Assert.Equal(
            validCode
                ? AccountDeactivationStatus.Success
                : AccountDeactivationStatus.InvalidSecondFactor,
            result);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(!validCode, account.IsActive);

        Assert.Equal(
            validCode ? 8 : 9,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        Assert.Equal(
            !validCode,
            await fixture.Db.AccountSessions.AnyAsync(
                item =>
                    item.UserId == user.Id &&
                    item.RevokedAt == null));
    }
}

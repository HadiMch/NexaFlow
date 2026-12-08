using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaManagementRejectionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InvalidCredentials_CannotDisableMfa(
        bool invalidPassword)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-disable-reject");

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
                invalidPassword
                    ? "incorrect-password"
                    : AuthenticationTestFixture.Password,
                invalidPassword
                    ? enrollment.RecoveryCodes[1]
                    : "incorrect-code",
                true,
                AccountMfaManagementAction.Disable,
                CancellationToken.None);

        Assert.Equal(
            invalidPassword
                ? AccountMfaOperationStatus.InvalidPassword
                : AccountMfaOperationStatus.InvalidCode,
            result.Status);

        Assert.Null(result.Value);

        Assert.True(
            (await fixture.ReloadUserAsync(user.Id))
                .TwoFactorEnabled);

        Assert.Equal(9,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        Assert.True(await fixture.Db.AccountMfaAuthenticators
            .AnyAsync(item => item.UserId == user.Id));
    }
}

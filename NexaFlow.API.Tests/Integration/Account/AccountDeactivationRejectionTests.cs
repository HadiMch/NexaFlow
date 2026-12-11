using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountDeactivationRejectionTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("session")]
    [InlineData("stamp")]
    public async Task InvalidAuthorization_PreservesAccount(
        string failure)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "deactivation-rejection");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var stamp = user.SecurityStamp;

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountDeactivationService>()
            .DeactivateAsync(
                user.Id,
                failure == "session"
                    ? Guid.NewGuid()
                    : session.Id,
                failure == "stamp"
                    ? Guid.NewGuid().ToString()
                    : stamp!,
                failure == "password"
                    ? "IncorrectPassword!2026"
                    : AuthenticationTestFixture.Password,
                null,
                false,
                CancellationToken.None);

        Assert.Equal(
            failure == "password"
                ? AccountDeactivationStatus.InvalidPassword
                : AccountDeactivationStatus.InvalidSession,
            result);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.IsActive);
        Assert.Equal(stamp, account.SecurityStamp);

        Assert.True(await fixture.Db.AccountSessions
            .AnyAsync(item =>
                item.Id == session.Id &&
                item.RevokedAt == null));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type ==
                    AccountSecurityEventType.AccountDeactivated));
    }
}

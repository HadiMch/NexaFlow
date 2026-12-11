using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountDeactivationTests
{
    [Fact]
    public async Task Deactivation_DisablesAccountAndRevokesAllSessions()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "deactivation-success");

        var first = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var second = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var originalStamp = user.SecurityStamp;

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountDeactivationService>()
            .DeactivateAsync(
                user.Id,
                first.Id,
                originalStamp!,
                AuthenticationTestFixture.Password,
                null,
                false,
                CancellationToken.None);

        Assert.Equal(
            AccountDeactivationStatus.Success,
            result);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.False(account.IsActive);
        Assert.NotEqual(originalStamp, account.SecurityStamp);

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, sessions.Count);
        Assert.Contains(sessions, item => item.Id == first.Id);
        Assert.Contains(sessions, item => item.Id == second.Id);
        Assert.All(sessions, item =>
            Assert.NotNull(item.RevokedAt));

        Assert.Equal(1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityEventType.AccountDeactivated));
    }
}

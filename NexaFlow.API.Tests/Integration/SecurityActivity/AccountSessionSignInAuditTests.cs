using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSessionSignInAuditTests
{
    [Fact]
    public async Task SignIn_AuditPersistenceFailure_RollsBackSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("signin-audit-failure");

        using var scope = fixture.CreateIndependentScope();

        var signIn = scope.ServiceProvider
            .GetRequiredService<AccountSessionSignInService>();

        fixture.SecurityEventFailure.FailNextWrite();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => signIn.SignInAsync(
                user,
                "Test Browser",
                CancellationToken.None));

        fixture.Db.ChangeTracker.Clear();

        Assert.Empty(await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());
    }
}
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionSignInSecurityTests
{
    [Theory]
    [InlineData("security-stamp")]
    [InlineData("password-hash")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("two-factor")]
    public async Task SignIn_RejectsObsoleteAccountState(
        string change)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "stale-session-state");

        using var signInScope = fixture.CreateIndependentScope();
        using var mutationScope = fixture.CreateIndependentScope();

        var signInDb = signInScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var mutationDb = mutationScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var staleAccount = await signInDb.Users
            .SingleAsync(item => item.Id == user.Id);

        var currentAccount = await mutationDb.Users
            .SingleAsync(item => item.Id == user.Id);

        switch (change)
        {
            case "security-stamp":
                currentAccount.SecurityStamp =
                    Guid.NewGuid().ToString("N");
                break;

            case "password-hash":
                currentAccount.PasswordHash = "changed-hash";
                break;

            case "inactive":
                currentAccount.IsActive = false;
                break;

            case "unconfirmed":
                currentAccount.EmailConfirmed = false;
                break;

            case "two-factor":
                currentAccount.TwoFactorEnabled = true;
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported account mutation.");
        }

        await mutationDb.SaveChangesAsync();

        var signIn = signInScope.ServiceProvider
            .GetRequiredService<AccountSessionSignInService>();

        var result = await signIn.SignInAsync(
            staleAccount,
            "Test Browser",
            CancellationToken.None);

        Assert.False(result);

        Assert.False(await fixture.Db.AccountSessions
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));
    }
}

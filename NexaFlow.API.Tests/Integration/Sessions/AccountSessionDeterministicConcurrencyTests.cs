using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionDeterministicConcurrencyTests
{
    [Theory]
    [InlineData("security-stamp")]
    [InlineData("password")]
    [InlineData("deactivation")]
    public async Task Login_RejectsConcurrentAccountSecurityChange(
        string change)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "concurrent-session");

        var csrf = await fixture.GetCsrfAsync();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var gate = fixture.SessionConcurrency.Arm(1);

        var pending = fixture.LoginAsync(csrf, user.Email!);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            using var scope = fixture.CreateIndependentScope();

            var users = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var account = await users.FindByIdAsync(user.Id);

            Assert.NotNull(account);

            IdentityResult result;

            switch (change)
            {
                case "security-stamp":
                    result = await users.UpdateSecurityStampAsync(account);
                    break;

                case "password":
                    var token = await users
                        .GeneratePasswordResetTokenAsync(account);

                    result = await users.ResetPasswordAsync(
                        account,
                        token,
                        "New-Secure-Password-2026!");
                    break;

                case "deactivation":
                    account.IsActive = false;
                    result = await users.UpdateAsync(account);
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported security change.");
            }

            Assert.True(
                result.Succeeded,
                string.Join(
                    ", ",
                    result.Errors.Select(error => error.Description)));
        }
        finally
        {
            fixture.SessionConcurrency.Disarm();
        }

        using var login = await pending.WaitAsync(timeout.Token);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            login.StatusCode);

        if (login.Headers.TryGetValues(
            "Set-Cookie",
            out var cookies))
        {
            Assert.DoesNotContain(
                cookies,
                cookie => cookie.StartsWith(
                    "__Host-NexaFlow.Auth.",
                    StringComparison.Ordinal));
        }

        Assert.False(await fixture.Db.AccountSessions
            .AsNoTracking()
            .AnyAsync(session => session.UserId == user.Id));
    }
}

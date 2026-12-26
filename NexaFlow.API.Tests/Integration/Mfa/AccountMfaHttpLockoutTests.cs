using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaHttpLockoutTests
{
    [Fact]
    public async Task LockedAccount_MfaCompletionReturns429AndRetryAfter()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-http-lockout");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaHttpTestHelper.IssueAsync(
            fixture, user.Email!);

        using (var scope = fixture.CreateIndependentScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var manager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var account = await db.Users
                .SingleAsync(item => item.Id == user.Id);

            for (var i = 0; i < 5; i++)
            {
                var failed = await manager.AccessFailedAsync(account);
                Assert.True(failed.Succeeded);
            }
        }

        using var response = await AccountMfaHttpTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            response.StatusCode);

        Assert.NotNull(response.Headers.RetryAfter);

        var body = await response.Content.ReadFromJsonAsync<
            LockoutResponse>();

        Assert.NotNull(body);
        Assert.Equal("account_locked", body.Code);
        Assert.True(body.RetryAfterSeconds > 0);
    }

    private sealed record LockoutResponse(
        string Code,
        int RetryAfterSeconds);
}

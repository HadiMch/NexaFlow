using System.Net;
using System.Text.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountLoginLockoutTests
{
    [Fact]
    public async Task Login_FifthFailedAttempt_ReturnsLockoutDetails()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-five");

        HttpResponseMessage? response = null;

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var csrf = await fixture.GetCsrfAsync();

            response?.Dispose();

            response = await fixture.LoginAsync(
                csrf,
                user.Email!,
                "Definitely-Wrong-Password!");

            if (attempt < 5)
            {
                Assert.Equal(
                    HttpStatusCode.Unauthorized,
                    response.StatusCode);
            }
        }

        using (response)
        {
            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                response!.StatusCode);

            Assert.True(
                response.Headers.RetryAfter is not null);

            Assert.True(
                response.Headers.RetryAfter!.Delta.HasValue);

            using var body = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync());

            Assert.Equal(
                "account_locked",
                body.RootElement.GetProperty("code").GetString());

            var retrySeconds = body.RootElement
                .GetProperty("retryAfterSeconds")
                .GetInt32();

            Assert.InRange(retrySeconds, 1, 900);
        }
    }

    [Fact]
    public async Task Login_CorrectPasswordDuringLockout_RemainsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-correct");

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var csrf = await fixture.GetCsrfAsync();

            using var response = await fixture.LoginAsync(
                csrf,
                user.Email!,
                "Definitely-Wrong-Password!");
        }

        var correctPasswordCsrf = await fixture.GetCsrfAsync();

        using var lockedResponse = await fixture.LoginAsync(
            correctPasswordCsrf,
            user.Email!,
            AuthenticationTestFixture.Password);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            lockedResponse.StatusCode);

        Assert.False(
            lockedResponse.Headers.Contains("Set-Cookie") &&
            lockedResponse.Headers.GetValues("Set-Cookie")
                .Any(value => value.StartsWith(
                    "__Host-NexaFlow.Auth.",
                    StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Login_LockedAccount_ReturnsRetryAfterHeader()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-header");

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var csrf = await fixture.GetCsrfAsync();

            using var response = await fixture.LoginAsync(
                csrf,
                user.Email!,
                "Definitely-Wrong-Password!");
        }

        var csrfAfterLockout = await fixture.GetCsrfAsync();

        using var responseAfterLockout = await fixture.LoginAsync(
            csrfAfterLockout,
            user.Email!,
            "Another-Wrong-Password!");

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            responseAfterLockout.StatusCode);

        Assert.True(
            responseAfterLockout.Headers.RetryAfter is not null);
    }
}

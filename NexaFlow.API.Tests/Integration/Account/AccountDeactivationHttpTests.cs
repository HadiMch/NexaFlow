using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountDeactivationHttpTests
{
    private const string Endpoint = "/api/account/deactivation";

    private static object ValidRequest(
        string password = AuthenticationTestFixture.Password,
        bool confirm = true) => new
        {
            Password = password,
            ConfirmDeactivation = confirm,
            Code = (string?)null,
            UseRecoveryCode = false
        };

    private static async Task<string> LoginAndGetCsrfAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf,
            email);

        Assert.True(
            login.IsSuccessStatusCode,
            $"Login failed: {(int)login.StatusCode}");

        return await fixture.GetCsrfAsync();
    }

    [Fact]
    public async Task Deactivation_UnauthenticatedRequest_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deactivation_MissingAntiforgeryToken_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-http-missing-csrf");

        await LoginAndGetCsrfAsync(fixture, user.Email!);

        using var response = await fixture.Client.PostAsJsonAsync(
            Endpoint,
            ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(true, response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Deactivation_InvalidAntiforgeryToken_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-http-invalid-csrf");

        await LoginAndGetCsrfAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            "invalid-antiforgery-token",
            ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var account = await fixture.ReloadUserAsync(user.Id);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task Deactivation_MissingExplicitConfirmation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-http-confirmation");

        var csrf = await LoginAndGetCsrfAsync(
            fixture,
            user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            ValidRequest(confirm: false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(true, response.Headers.CacheControl?.NoStore);

        var account = await fixture.ReloadUserAsync(user.Id);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task Deactivation_InvalidPassword_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-http-password");

        var csrf = await LoginAndGetCsrfAsync(
            fixture,
            user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            ValidRequest("WrongPassword123!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(true, response.Headers.CacheControl?.NoStore);

        var account = await fixture.ReloadUserAsync(user.Id);
        Assert.True(account.IsActive);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type ==
                    NexaFlow.API.Models.AccountSecurityEventType.AccountDeactivated));
    }

    [Fact]
    public async Task Deactivation_ValidRequest_DisablesAccountAndRevokesSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-http-success");

        var csrf = await LoginAndGetCsrfAsync(
            fixture,
            user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            ValidRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(true, response.Headers.CacheControl?.NoStore);

        var account = await fixture.ReloadUserAsync(user.Id);
        Assert.False(account.IsActive);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        Assert.True(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type ==
                    NexaFlow.API.Models.AccountSecurityEventType.AccountDeactivated));
    }

    [Fact]
    public async Task PasskeyOptions_WithoutEligiblePasskey_ReturnsConflict()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        var user = await fixture.CreateUserAsync(
            "deactivation-http-passkey-unavailable");

        var csrf = await LoginAndGetCsrfAsync(
            fixture,
            user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            $"{Endpoint}/passkey/options",
            csrf);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(true, response.Headers.CacheControl?.NoStore);

        var account = await fixture.ReloadUserAsync(user.Id);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task AccountDeactivation_RateLimit_PreservesAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deactivation-rate-limit");

        var csrf = await LoginAndGetCsrfAsync(
            fixture, user.Email!);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                ValidRequest(confirm: false));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        using var blocked = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            ValidRequest());

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            blocked.StatusCode);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.IsActive);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type ==
                    NexaFlow.API.Models.AccountSecurityEventType.AccountDeactivated));

        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}

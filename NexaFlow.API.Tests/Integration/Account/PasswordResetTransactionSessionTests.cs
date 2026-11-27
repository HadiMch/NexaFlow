using System.Net;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionSessionTests
{
    [Fact]
    public async Task SuccessfulReset_RevokesExistingAuthenticationCookie()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-session-revocation");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var before = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token))).Succeeded);

        using var after = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            after.StatusCode);
    }

    [Fact]
    public async Task FailedReset_PreservesExistingAuthenticationCookie()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-session-preservation");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(
                request.Id,
                token,
                AuthenticationTestFixture.Password));

        Assert.False(result.Succeeded);

        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SuccessfulReset_OnlyNewPasswordCanAuthenticate()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-session-new-password");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token))).Succeeded);

        var csrf = await fixture.GetCsrfAsync();

        using var oldLogin = await fixture.LoginAsync(
            csrf,
            user.Email!,
            AuthenticationTestFixture.Password);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldLogin.StatusCode);

        using var newLogin = await fixture.LoginAsync(
            csrf,
            user.Email!,
            NewPassword);

        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

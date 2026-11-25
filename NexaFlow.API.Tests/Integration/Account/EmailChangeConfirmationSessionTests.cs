using System.Net;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationSessionTests
{
    private const string AuthCookieName =
        "__Host-NexaFlow.Auth";

    [Fact]
    public async Task SuccessfulConfirmation_RevokesExistingAuthenticationCookie()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-cookie-revocation");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            login.StatusCode);

        var originalCookie = ReadAuthCookie(login);

        using var replayClient =
            fixture.CreateCookieReplayClient();

        Assert.True(
            replayClient.DefaultRequestHeaders
                .TryAddWithoutValidation(
                    "Cookie",
                    originalCookie));

        using var before =
            await replayClient.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            before.StatusCode);

        var reloadedUser =
            await fixture.ReloadUserAsync(user.Id);

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(
                    fixture,
                    reloadedUser);

        using var scope =
            fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        // The original browser session must be rejected.
        using var browserResponse =
            await fixture.Client.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            browserResponse.StatusCode);

        // A copied authentication cookie must also fail.
        using var replayResponse =
            await replayClient.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            replayResponse.StatusCode);
    }

    [Fact]
    public async Task SuccessfulConfirmation_AllowsLoginWithNewEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-new-login");

        var originalEmail = user.Email!;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        var csrf = await fixture.GetCsrfAsync();

        using var oldEmailLogin =
            await fixture.LoginAsync(
                csrf,
                originalEmail);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldEmailLogin.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var newEmailLogin =
            await fixture.LoginAsync(
                csrf,
                verification.Request.NewEmail);

        Assert.Equal(
            HttpStatusCode.OK,
            newEmailLogin.StatusCode);

        using var session =
            await fixture.Client.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            session.StatusCode);
    }

    [Fact]
    public async Task RejectedConfirmation_PreservesExistingSession()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-session-preserved");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            login.StatusCode);

        var originalCookie = ReadAuthCookie(login);

        var reloadedUser =
            await fixture.ReloadUserAsync(user.Id);

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(
                    fixture,
                    reloadedUser);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus
                .InvalidVerification,
            result.Status);

        using var session =
            await fixture.Client.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            session.StatusCode);

        using var replayClient =
            fixture.CreateCookieReplayClient();

        Assert.True(
            replayClient.DefaultRequestHeaders
                .TryAddWithoutValidation(
                    "Cookie",
                    originalCookie));

        using var replayResponse =
            await replayClient.GetAsync(
                "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            replayResponse.StatusCode);
    }

    private static string ReadAuthCookie(
        HttpResponseMessage response)
    {
        Assert.True(
            response.Headers.TryGetValues(
                "Set-Cookie",
                out var cookies));

        var cookie = Assert.Single(
            cookies!,
            item => item.StartsWith(
                AuthCookieName + "=",
                StringComparison.Ordinal));

        return cookie.Split(';', 2)[0];
    }
}
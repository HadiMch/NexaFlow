using System.Net;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordRateLimitTests
{
    private const string Endpoint =
        "/api/account/change-password";

    private const string NewPassword =
        "NexaFlowRateLimit!2026SecurePassword";

    [Fact]
    public async Task SixthPasswordChangeAttempt_IsRateLimited()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-rate-limit");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalHash = original.PasswordHash;
        var originalStamp = original.SecurityStamp;

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var response =
                await fixture.PostWithCsrfAsync(
                    Endpoint,
                    csrf,
                    new
                    {
                        CurrentPassword =
                            "IncorrectPassword!2026",
                        NewPassword,
                        ConfirmNewPassword = NewPassword
                    });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        // Even a correct password must be rate-limited
        // once the account exhausts its request allowance.
        using var blocked =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            blocked.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, storedUser.PasswordHash);
        Assert.Equal(originalStamp, storedUser.SecurityStamp);

        // Rate limiting must not terminate authentication.
        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        // Another account on the same client IP must
        // have its own independent rate-limit allowance.
        var otherUser = await fixture.CreateUserAsync(
            "password-rate-limit-other");

        var otherLoginCsrf =
            await fixture.GetCsrfAsync();

        using var otherLogin =
            await fixture.LoginAsync(
                otherLoginCsrf,
                otherUser.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            otherLogin.StatusCode);

        var otherCsrf = await fixture.GetCsrfAsync();

        using var otherChange =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                otherCsrf,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.NoContent,
            otherChange.StatusCode);
    }
}
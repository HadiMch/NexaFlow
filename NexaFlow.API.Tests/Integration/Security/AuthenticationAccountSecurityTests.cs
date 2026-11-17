
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationAccountSecurityTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task RestrictedAccounts_CannotLogin(
        bool emailConfirmed,
        bool isActive)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "restricted",
            emailConfirmed,
            isActive);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            login.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            me.StatusCode);
    }

    [Fact]
    public async Task RepeatedInvalidPasswords_LockAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "lockout");

        var csrf = await fixture.GetCsrfAsync();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var response = await fixture.LoginAsync(
                csrf,
                user.Email!,
                "IncorrectPassword!2026");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);

            var currentUser =
                await fixture.ReloadUserAsync(user.Id);

            var locked = await fixture.Users
                .IsLockedOutAsync(currentUser);

            if (attempt < 5)
            {
                Assert.False(locked);

                Assert.Equal(
                    attempt,
                    await fixture.Users
                        .GetAccessFailedCountAsync(currentUser));
            }
            else
            {
                Assert.True(locked);
            }
        }

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.True(
            await fixture.Users.IsLockedOutAsync(storedUser));

        // Even the correct password cannot bypass lockout.
        using var lockedLogin = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            lockedLogin.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            me.StatusCode);
    }
}

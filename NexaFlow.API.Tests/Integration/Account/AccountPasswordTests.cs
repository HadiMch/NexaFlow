using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordTests
{
    private const string Endpoint =
        "/api/account/change-password";

    private const string NewPassword =
        "NexaFlowNew!2026SecurePassword";

    [Fact]
    public async Task AnonymousUser_CannotChangePassword()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var response =
            await fixture.Client.PostAsJsonAsync(
                Endpoint,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task ValidPasswordChange_UpdatesStoredPassword()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-change");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalHash = original.PasswordHash;
        var originalStamp = original.SecurityStamp;

        var csrf = await fixture.GetCsrfAsync();

        using var response =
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
            HttpStatusCode.NoContent,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(
            originalHash,
            storedUser.PasswordHash);

        Assert.NotEqual(
            originalStamp,
            storedUser.SecurityStamp);

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedUser,
                NewPassword));

        Assert.False(
            await fixture.Users.CheckPasswordAsync(
                storedUser,
                AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task IncorrectCurrentPassword_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-incorrect");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalHash = original.PasswordHash;
        var originalStamp = original.SecurityStamp;

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    CurrentPassword = "IncorrectPassword!2026",
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, storedUser.PasswordHash);
        Assert.Equal(originalStamp, storedUser.SecurityStamp);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Theory]
    [InlineData("Short", "Short")]
    [InlineData("AAAAAAAAAAAAAA", "AAAAAAAAAAAAAA")]
    [InlineData(
        "NexaFlowNew!2026SecurePassword",
        "DifferentConfirmation!2026")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public async Task InvalidNewPassword_IsRejected(
        string? newPassword,
        string? confirmation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-validation");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword = newPassword,
                    ConfirmNewPassword = confirmation
                });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedUser,
                AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task ReusingCurrentPassword_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-reuse");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalStamp = original.SecurityStamp;

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword =
                        AuthenticationTestFixture.Password,
                    ConfirmNewPassword =
                        AuthenticationTestFixture.Password
                });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(
            originalStamp,
            storedUser.SecurityStamp);
    }

    private static async Task LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var login =
            await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }
}
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordSecurityTests
{
    private const string Endpoint =
        "/api/account/change-password";

    private const string NewPassword =
        "NexaFlowChanged!2026SecurePassword";

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-csrf-token")]
    public async Task InvalidOrMissingCsrf_RejectsPasswordChange(
        string? csrfToken)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-csrf");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalHash = original.PasswordHash;
        var originalStamp = original.SecurityStamp;

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            Endpoint);

        if (csrfToken is not null)
        {
            request.Headers.Add(
                "X-CSRF-TOKEN",
                csrfToken);
        }

        request.Content = JsonContent.Create(
            ValidPasswordRequest());

        using var response =
            await fixture.Client.SendAsync(request);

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

    [Fact]
    public async Task PasswordChange_CannotTargetAnotherAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var currentUser = await fixture.CreateUserAsync(
            "password-current");

        var otherUser = await fixture.CreateUserAsync(
            "password-other");

        var originalOtherHash = otherUser.PasswordHash;
        var originalOtherStamp = otherUser.SecurityStamp;

        await LoginAsync(fixture, currentUser.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    Id = otherUser.Id,
                    UserId = otherUser.Id,
                    Email = otherUser.Email,
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var storedCurrentUser =
            await fixture.ReloadUserAsync(currentUser.Id);

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedCurrentUser,
                NewPassword));

        var storedOtherUser =
            await fixture.ReloadUserAsync(otherUser.Id);

        Assert.Equal(
            originalOtherHash,
            storedOtherUser.PasswordHash);

        Assert.Equal(
            originalOtherStamp,
            storedOtherUser.SecurityStamp);

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedOtherUser,
                AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task PasswordChange_CannotModifyProtectedFields()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-overposting");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalEmail = original.Email;
        var originalUserName = original.UserName;
        var originalCreatedAt = original.CreatedAt;
        var originalLastLoginAt = original.LastLoginAt;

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
                    ConfirmNewPassword = NewPassword,
                    Email = "modified@example.com",
                    UserName = "modified-user",
                    IsActive = false,
                    EmailConfirmed = false,
                    TwoFactorEnabled = true,
                    LockoutEnabled = false,
                    AccessFailedCount = 99,
                    Role = "Admin",
                    Roles = new[] { "Admin" },
                    FirstName = "Modified",
                    LastName = "User",
                    CreatedAt = DateTime.UtcNow.AddYears(-10)
                });

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, storedUser.Email);
        Assert.Equal(originalUserName, storedUser.UserName);
        Assert.Equal(originalCreatedAt, storedUser.CreatedAt);
        Assert.Equal(originalLastLoginAt, storedUser.LastLoginAt);

        Assert.True(storedUser.IsActive);
        Assert.True(storedUser.EmailConfirmed);
        Assert.True(storedUser.LockoutEnabled);
        Assert.False(storedUser.TwoFactorEnabled);
        Assert.Equal(0, storedUser.AccessFailedCount);

        Assert.Null(storedUser.FirstName);
        Assert.Null(storedUser.LastName);

        Assert.Empty(
            await fixture.Users.GetRolesAsync(storedUser));

        Assert.True(
            await fixture.Users.CheckPasswordAsync(
                storedUser,
                NewPassword));
    }

    [Fact]
    public async Task DeactivatedAccount_CannotChangePassword()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-deactivated");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        var originalHash = storedUser.PasswordHash;

        storedUser.IsActive = false;

        var result =
            await fixture.Users.UpdateAsync(storedUser);

        Assert.True(result.Succeeded);

        using var response =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                ValidPasswordRequest());

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        var finalUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, finalUser.PasswordHash);
    }

    private static object ValidPasswordRequest()
    {
        return new
        {
            CurrentPassword =
                AuthenticationTestFixture.Password,
            NewPassword,
            ConfirmNewPassword = NewPassword
        };
    }

    private static async Task LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
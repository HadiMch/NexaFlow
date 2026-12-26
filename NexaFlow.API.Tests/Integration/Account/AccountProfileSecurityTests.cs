using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountProfileSecurityTests
{
    private const string Endpoint = "/api/account/profile";

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-csrf-token")]
    public async Task UpdateProfile_InvalidOrMissingCsrf_IsRejected(
        string? csrfToken)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-csrf");

        await LoginAsync(fixture, user.Email!);

        using var response = await UpdateProfileAsync(
            fixture,
            csrfToken,
            new
            {
                FirstName = "Unauthorized",
                LastName = "Change"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Null(storedUser.FirstName);
        Assert.Null(storedUser.LastName);
    }

    [Theory]
    [InlineData("", "User")]
    [InlineData("Test", "")]
    [InlineData("   ", "User")]
    [InlineData("Test", "   ")]
    [InlineData(null, "User")]
    [InlineData("Test", null)]
    [InlineData("Test\nName", "User")]
    [InlineData("Test", "User\tName")]
    public async Task UpdateProfile_InvalidNames_AreRejected(
        string? firstName,
        string? lastName)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-validation");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture,
            csrf,
            new
            {
                FirstName = firstName,
                LastName = lastName
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Null(storedUser.FirstName);
        Assert.Null(storedUser.LastName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateProfile_ExcessiveNameLength_IsRejected(
        bool excessiveFirstName)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-length");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture,
            csrf,
            new
            {
                FirstName = excessiveFirstName
                    ? new string('A', 101)
                    : "Test",

                LastName = excessiveFirstName
                    ? "User"
                    : new string('B', 101)
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Null(storedUser.FirstName);
        Assert.Null(storedUser.LastName);
    }

    [Fact]
    public async Task UpdateProfile_CannotModifyAnotherAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var currentUser = await fixture.CreateUserAsync(
            "profile-current");

        var otherUser = await fixture.CreateUserAsync(
            "profile-other");

        await LoginAsync(fixture, currentUser.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture,
            csrf,
            new
            {
                Id = otherUser.Id,
                UserId = otherUser.Id,
                FirstName = "Updated",
                LastName = "Profile"
            });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(profile);
        Assert.Equal(currentUser.Id, profile.Id);

        var storedCurrentUser =
            await fixture.ReloadUserAsync(currentUser.Id);

        Assert.Equal(
            "Updated",
            storedCurrentUser.FirstName);

        Assert.Equal(
            "Profile",
            storedCurrentUser.LastName);

        var storedOtherUser =
            await fixture.ReloadUserAsync(otherUser.Id);

        Assert.Null(storedOtherUser.FirstName);
        Assert.Null(storedOtherUser.LastName);
    }

    [Fact]
    public async Task UpdateProfile_CannotModifyProtectedAccountFields()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-overposting");

        await LoginAsync(fixture, user.Email!);

        var original =
            await fixture.ReloadUserAsync(user.Id);

        var originalEmail = original.Email;
        var originalUserName = original.UserName;
        var originalPasswordHash = original.PasswordHash;
        var originalSecurityStamp = original.SecurityStamp;
        var originalCreatedAt = original.CreatedAt;
        var originalLastLoginAt = original.LastLoginAt;

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture,
            csrf,
            new
            {
                FirstName = "Updated",
                LastName = "User",
                Email = "modified@example.com",
                UserName = "modified-user",
                EmailConfirmed = false,
                IsActive = false,
                PasswordHash = "modified-hash",
                SecurityStamp = "modified-stamp",
                TwoFactorEnabled = true,
                LockoutEnabled = false,
                AccessFailedCount = 99,
                CreatedAt = DateTime.UtcNow.AddYears(-10),
                LastLoginAt = DateTime.UtcNow.AddYears(-5),
                Role = "Admin",
                Roles = new[] { "Admin" }
            });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal("Updated", storedUser.FirstName);
        Assert.Equal("User", storedUser.LastName);

        Assert.Equal(originalEmail, storedUser.Email);
        Assert.Equal(originalUserName, storedUser.UserName);
        Assert.Equal(originalPasswordHash, storedUser.PasswordHash);
        Assert.Equal(originalSecurityStamp, storedUser.SecurityStamp);
        Assert.Equal(originalCreatedAt, storedUser.CreatedAt);
        Assert.Equal(originalLastLoginAt, storedUser.LastLoginAt);

        Assert.True(storedUser.EmailConfirmed);
        Assert.True(storedUser.IsActive);
        Assert.True(storedUser.LockoutEnabled);
        Assert.False(storedUser.TwoFactorEnabled);
        Assert.Equal(0, storedUser.AccessFailedCount);

        Assert.Empty(
            await fixture.Users.GetRolesAsync(storedUser));

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task DeactivatedAccount_CannotAccessOrUpdateProfile()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-deactivated");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        storedUser.IsActive = false;

        var result =
            await fixture.Users.UpdateAsync(storedUser);

        Assert.True(result.Succeeded);

        using var readResponse =
            await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            readResponse.StatusCode);

        using var updateResponse = await UpdateProfileAsync(
            fixture,
            csrf,
            new
            {
                FirstName = "Blocked",
                LastName = "User"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            updateResponse.StatusCode);

        var finalUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Null(finalUser.FirstName);
        Assert.Null(finalUser.LastName);
    }

    private static async Task LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.LoginAsync(csrf, email);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    private static async Task<HttpResponseMessage> UpdateProfileAsync(
        AuthenticationTestFixture fixture,
        string? csrfToken,
        object body)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            Endpoint);

        if (csrfToken is not null)
        {
            request.Headers.Add(
                "X-CSRF-TOKEN",
                csrfToken);
        }

        request.Content = JsonContent.Create(body);

        return await fixture.Client.SendAsync(request);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid\nName")]
    [InlineData("Invalid\tName")]
    [InlineData(null)]
    public async Task InvalidDisplayNameOnlyUpdate_IsRejected(
        string? displayName)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-invalid-display");

        await LoginAsync(fixture, user.Email!);

        var original = await fixture.ReloadUserAsync(user.Id);
        var originalName = original.DisplayName;

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture, csrf, new { DisplayName = displayName });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalName, stored.DisplayName);
    }

    [Fact]
    public async Task ExcessiveDisplayNameLength_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-display-length");

        await LoginAsync(fixture, user.Email!);

        var original = await fixture.ReloadUserAsync(user.Id);
        var originalName = original.DisplayName;

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture, csrf, new { DisplayName = new string('A', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalName, stored.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-csrf-token")]
    public async Task DisplayNameUpdate_InvalidCsrf_IsRejected(
        string? csrfToken)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-display-csrf");

        await LoginAsync(fixture, user.Email!);

        var original = await fixture.ReloadUserAsync(user.Id);
        var originalName = original.DisplayName;

        using var response = await UpdateProfileAsync(
            fixture, csrfToken,
            new { DisplayName = "Unauthorized Identity" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalName, stored.DisplayName);
    }

    [Fact]
    public async Task EmptyProfileUpdate_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-empty-update");

        await LoginAsync(fixture, user.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await UpdateProfileAsync(
            fixture, csrf, new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

}

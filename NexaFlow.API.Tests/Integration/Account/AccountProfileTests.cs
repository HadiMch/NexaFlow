using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountProfileTests
{
    private const string Endpoint = "/api/account/profile";

    [Fact]
    public async Task AnonymousUser_CannotReadProfile()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var response =
            await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUser_CannotUpdateProfile()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var response =
            await fixture.Client.PutAsJsonAsync(
                Endpoint,
                new
                {
                    FirstName = "Test",
                    LastName = "User"
                });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedUser_CanReadOwnProfileWithoutWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "account-profile");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response =
            await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(profile);
        Assert.Equal(user.Id, profile.Id);
        Assert.Equal(user.Email, profile.Email);
        Assert.True(profile.EmailConfirmed);
        Assert.Null(profile.FirstName);
        Assert.Null(profile.LastName);
        Assert.NotNull(profile.LastLoginAt);
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    [Fact]
    public async Task AuthenticatedUser_CanUpdateOwnProfile()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "account-update");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var token = await fixture.GetCsrfAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            Endpoint);

        request.Headers.Add("X-CSRF-TOKEN", token);

        request.Content = JsonContent.Create(new
        {
            FirstName = "  Test  ",
            LastName = "  User  "
        });

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(profile);
        Assert.Equal("Test", profile.FirstName);
        Assert.Equal("User", profile.LastName);
        Assert.Equal(user.Email, profile.Email);
        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal("Test", storedUser.FirstName);
        Assert.Equal("User", storedUser.LastName);

        using var readResponse =
            await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);

        var savedProfile = await readResponse.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(savedProfile);
        Assert.Equal("Test", savedProfile.FirstName);
        Assert.Equal("User", savedProfile.LastName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisplayNameOnlyUpdate_PreservesExistingNames(
        bool hasLegacyNames)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "profile-display-only");

        user.FirstName = hasLegacyNames ? "Legacy" : null;
        user.LastName = hasLegacyNames ? "User" : null;
        user.DisplayName = "Original Identity";

        Assert.True(
            (await fixture.Users.UpdateAsync(user)).Succeeded);

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Put, Endpoint);

        request.Headers.Add("X-CSRF-TOKEN", csrf);

        request.Content = JsonContent.Create(new
        {
            DisplayName = "  Updated Identity  "
        });

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(profile);
        Assert.Equal("Updated Identity", profile.DisplayName);
        Assert.Equal(user.FirstName, profile.FirstName);
        Assert.Equal(user.LastName, profile.LastName);
        Assert.Equal(user.Email, profile.Email);
        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal("Updated Identity", stored.DisplayName);
        Assert.Equal(hasLegacyNames ? "Legacy" : null, stored.FirstName);
        Assert.Equal(hasLegacyNames ? "User" : null, stored.LastName);

        using var read = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        var persisted = await read.Content
            .ReadFromJsonAsync<AccountProfileDto>();

        Assert.NotNull(persisted);
        Assert.Equal("Updated Identity", persisted.DisplayName);
    }

}

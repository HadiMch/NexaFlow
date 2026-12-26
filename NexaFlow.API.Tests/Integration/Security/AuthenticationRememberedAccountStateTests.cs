using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedAccountStateTests
{
    [Theory]
    [InlineData("security-stamp")]
    [InlineData("unconfirmed-email")]
    [InlineData("locked-account")]
    [InlineData("inactive-account")]
    public async Task Discovery_RejectsInvalidAccountState(
        string state)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("remembered-account-state");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var account = await fixture.Db.Users
            .SingleAsync(item => item.Id == user.Id);

        switch (state)
        {
            case "security-stamp":
                account.SecurityStamp = Guid.NewGuid().ToString("N");
                break;

            case "unconfirmed-email":
                account.EmailConfirmed = false;
                break;

            case "inactive-account":
                account.IsActive = false;
                break;

            case "locked-account":
                account.LockoutEnabled = true;
                account.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);
                break;
        }

        await fixture.Db.SaveChangesAsync();

        fixture.ClearSessionSelection();
        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/remembered-sessions/list",
            csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var accounts = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(accounts);
        Assert.Empty(accounts);
    }
}

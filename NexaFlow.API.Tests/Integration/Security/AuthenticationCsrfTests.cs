
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationCsrfTests
{
    [Fact]
    public async Task Logout_InvalidOrMissingCsrf_PreservesSession()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "logout-csrf");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            login.StatusCode);

        // Missing CSRF token must reject logout.
        using var missingCsrf = await fixture.Client.PostAsync(
            "/api/auth/logout",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            missingCsrf.StatusCode);

        using var meAfterMissingCsrf =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            meAfterMissingCsrf.StatusCode);

        // Invalid CSRF token must also reject logout.
        using var invalidRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/logout");

        invalidRequest.Headers.Add(
            "X-CSRF-TOKEN",
            "invalid-logout-csrf-token");

        using var invalidCsrf =
            await fixture.Client.SendAsync(invalidRequest);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalidCsrf.StatusCode);

        using var meAfterInvalidCsrf =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            meAfterInvalidCsrf.StatusCode);

        // Valid CSRF token must permit logout.
        var validCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            validCsrf);

        Assert.Equal(
            HttpStatusCode.NoContent,
            logout.StatusCode);

        using var meAfterLogout =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            meAfterLogout.StatusCode);
    }

    [Fact]
    public async Task BusinessMutations_RequireValidCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "business-csrf");

        var workspace = await fixture.CreateWorkspaceAsync(
            user);

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            login.StatusCode);

        fixture.SelectWorkspace(workspace.Id);

        var customerEmail =
            $"csrf-{Guid.NewGuid():N}@example.com";

        var customer = new
        {
            Name = "Unauthorized CSRF Customer",
            Email = customerEmail,
            Phone = "76999999"
        };

        // Missing token must reject customer creation.
        using var missingCsrf =
            await fixture.Client.PostAsJsonAsync(
                "/api/customers",
                customer);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            missingCsrf.StatusCode);

        var missingBody =
            await missingCsrf.Content.ReadAsStringAsync();

        Assert.Contains(
            "Invalid or missing CSRF token.",
            missingBody);

        // Invalid token must also reject the mutation.
        using var invalidRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customers");

        invalidRequest.Headers.Add(
            "X-CSRF-TOKEN",
            "invalid-csrf-token");

        invalidRequest.Content = JsonContent.Create(customer);

        using var invalidCsrf =
            await fixture.Client.SendAsync(invalidRequest);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalidCsrf.StatusCode);

        // Rejected mutations must not create records.
        var customerCount = await fixture.Db.Customers
            .AsNoTracking()
            .CountAsync(c =>
                c.WorkspaceId == workspace.Id);

        Assert.Equal(0, customerCount);

        // A valid token must reach the CRM controller.
        var validToken = await fixture.GetCsrfAsync();

        using var validRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/customeractivities");

        validRequest.Headers.Add(
            "X-CSRF-TOKEN",
            validToken);

        validRequest.Content = JsonContent.Create(new
        {
            CustomerId = int.MaxValue,
            Type = "Call",
            Description = "CSRF validation test"
        });

        using var validResponse =
            await fixture.Client.SendAsync(validRequest);

        // Customer does not exist, but CSRF validation passed.
        Assert.Equal(
            HttpStatusCode.NotFound,
            validResponse.StatusCode);

        // The test account must still be authenticated.
        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            me.StatusCode);
    }
}

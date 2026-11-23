
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationCsrfMethodTests
{
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task AuthenticatedUnsafeMethods_RequireCsrfToken(
        string method)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            $"csrf-method-{method.ToLowerInvariant()}");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Send a state-changing request without a CSRF header.
        using var request = new HttpRequestMessage(
            new HttpMethod(method),
            "/api/auth/logout");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        // Rejected CSRF requests must preserve authentication.
        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            me.StatusCode);
    }
}

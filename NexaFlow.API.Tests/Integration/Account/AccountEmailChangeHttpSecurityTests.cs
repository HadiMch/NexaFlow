using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeHttpSecurityTests
{
    [Theory]
    [InlineData(RequestEndpoint)]
    [InlineData(ConfirmEndpoint)]
    public async Task AnonymousRequest_IsRejected(string endpoint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var response = await fixture.Client.PostAsJsonAsync(
            endpoint,
            CreateBody(endpoint));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData(RequestEndpoint, null)]
    [InlineData(RequestEndpoint, "invalid-csrf")]
    [InlineData(ConfirmEndpoint, null)]
    [InlineData(ConfirmEndpoint, "invalid-csrf")]
    public async Task MissingOrInvalidCsrf_IsRejected(
        string endpoint,
        string? csrf)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-csrf");

        await LoginAsync(fixture, user.Email!);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, endpoint);

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        request.Content = JsonContent.Create(
            CreateBody(endpoint));

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "Invalid or missing CSRF token.",
            body);

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(user.Email, stored.Email);
        Assert.Equal(0, stored.AccessFailedCount);
    }

    private static object CreateBody(string endpoint)
    {
        if (endpoint == RequestEndpoint)
        {
            return CreateRequest(CreateEmail());
        }

        return new
        {
            RequestId = Guid.NewGuid().ToString(),
            Token = "synthetic-invalid-token"
        };
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestCsrfTests
{
    private const string Endpoint =
        "/api/account/password-reset/request";

    [Fact]
    public async Task MissingCsrfToken_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        using var response = await fixture.Client.PostAsJsonAsync(
            Endpoint,
            new { Email = "synthetic@example.com" });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task InvalidCsrfToken_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            "invalid-csrf-token",
            new { Email = "synthetic@example.com" });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CsrfTokenWithoutMatchingCookie_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var csrf = await fixture.GetCsrfAsync();

        using var client = fixture.CreateCookieReplayClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post, Endpoint);

        request.Headers.Add("X-CSRF-TOKEN", csrf);

        request.Content = JsonContent.Create(
            new { Email = "synthetic@example.com" });

        using var response = await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task RejectedCsrfRequest_DoesNotEnterQueue()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        using var rejected = await fixture.Client.PostAsJsonAsync(
            Endpoint,
            new { Email = "rejected@example.com" });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            rejected.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        using var accepted = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            new { Email = "accepted@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);

        using var scope = fixture.CreateIndependentScope();

        var queue = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestQueue>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("accepted@example.com", item.Email);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestHttpTests
{
    private const string Endpoint =
        "/api/account/password-reset/request";

    [Fact]
    public async Task AnonymousRequest_IsAcceptedAndQueued()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var email = $"{Guid.NewGuid():N}@example.com";
        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint, csrf, new { Email = email });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        using var scope = fixture.CreateIndependentScope();

        var queue = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestQueue>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal(email, item.Email);
        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task Submission_DoesNotCreateDatabaseRequest()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var user = await fixture.CreateUserAsync(
            "reset-http-no-persistence");

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint, csrf, new { user.Email });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task DisabledRecovery_ReturnsServiceUnavailable()
    {
        await using var fixture = new AuthenticationTestFixture();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            new { Email = "disabled@example.com" });

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.NotNull(response.Headers.RetryAfter);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@")]
    [InlineData("@example.com")]
    [InlineData("user@example.com\r\n")]
    public async Task InvalidEmail_ReturnsBadRequest(string email)
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint, csrf, new { Email = email });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task GetRequest_IsNotAllowed()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        using var response = await fixture.Client.GetAsync(Endpoint);

        Assert.True(
            response.StatusCode == HttpStatusCode.MethodNotAllowed ||
            response.StatusCode == HttpStatusCode.Unauthorized);
    }
}

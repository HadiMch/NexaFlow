using System.Net;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestAvailabilityTests
{
    [Fact]
    public async Task FullQueue_ReturnsGenericServiceUnavailable()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        using var scope = fixture.CreateIndependentScope();

        var queue = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestQueue>();

        for (var index = 0;
             index < PasswordResetRequestQueue.DefaultCapacity;
             index++)
        {
            Assert.True(queue.TryEnqueue(
                new PasswordResetQueueItem(
                    $"queued-{index}@example.com",
                    DateTimeOffset.UtcNow)));
        }

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/account/password-reset/request",
            csrf,
            new { Email = "overflow@example.com" });

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        Assert.True(response.Headers.CacheControl?.NoStore);

        Assert.NotNull(response.Headers.RetryAfter);

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("overflow@example.com", body);
        Assert.Empty(fixture.EmailSender.Messages);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var first = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("queued-0@example.com", first.Email);
    }
}

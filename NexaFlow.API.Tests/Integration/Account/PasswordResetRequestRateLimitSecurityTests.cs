using System.Net;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestRateLimitSecurityTests
{
    [Fact]
    public async Task RateLimitedResponse_IsGenericAndNotCacheable()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var csrf = await fixture.GetCsrfAsync();

        const string endpoint =
            "/api/account/password-reset/request";

        for (var index = 0; index < 5; index++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                endpoint,
                csrf,
                new { Email = $"synthetic-{index}@example.com" });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        const string email = "private@example.com";

        using var rejected = await fixture.PostWithCsrfAsync(
            endpoint,
            csrf,
            new { Email = email });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        Assert.True(rejected.Headers.CacheControl?.NoStore);

        var body = await rejected.Content.ReadAsStringAsync();

        Assert.Contains("Too many requests", body);
        Assert.DoesNotContain(email, body);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

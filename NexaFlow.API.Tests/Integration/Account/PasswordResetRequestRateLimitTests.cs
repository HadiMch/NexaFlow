using System.Net;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestRateLimitTests
{
    private const string Endpoint =
        "/api/account/password-reset/request";

    [Fact]
    public async Task SixthRequestFromSameIp_IsRateLimited()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 5; index++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    Email = $"synthetic-{index}@example.com"
                });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        using var rejected = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            new { Email = "sixth@example.com" });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);
    }

    [Fact]
    public async Task ForwardedHeader_CannotBypassRateLimit()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 6; index++)
        {
            fixture.Client.DefaultRequestHeaders.Remove(
                "X-Forwarded-For");

            fixture.Client.DefaultRequestHeaders.Add(
                "X-Forwarded-For",
                $"192.0.2.{index + 1}");

            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new
                {
                    Email = $"forwarded-{index}@example.com"
                });

            Assert.Equal(
                index < 5
                    ? HttpStatusCode.Accepted
                    : HttpStatusCode.TooManyRequests,
                response.StatusCode);
        }
    }
}

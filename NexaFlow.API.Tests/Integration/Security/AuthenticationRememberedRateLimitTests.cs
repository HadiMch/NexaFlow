using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedRateLimitTests
{
    [Fact]
    public async Task Discovery_RejectsRequestsExceedingRateLimit()
    {
        await using var fixture = new AuthenticationTestFixture();

        var csrf = await fixture.GetCsrfAsync();

        for (var attempt = 0; attempt < 20; attempt++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                "/api/auth/remembered-sessions/list",
                csrf);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejected = await fixture.PostWithCsrfAsync(
            "/api/auth/remembered-sessions/list",
            csrf);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);
    }
}

using System.Net;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpRateLimitTests
{
    [Theory]
    [InlineData("register", 5, false)]
    [InlineData("register", 5, true)]
    [InlineData("resend", 5, false)]
    [InlineData("resend", 5, true)]
    [InlineData("confirm", 10, false)]
    [InlineData("confirm", 10, true)]
    public async Task RateLimit_IsEnforced(
        string operation,
        int limit,
        bool spoofForwardedAddress)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;
        var csrf = await fixture.GetCsrfAsync();

        var endpoint =
            AccountRegistrationHttpRequestBodies.Endpoint(
                operation);

        var body =
            AccountRegistrationHttpRequestBodies.Create(
                test, operation);

        var expected = operation == "confirm"
            ? HttpStatusCode.BadRequest
            : HttpStatusCode.Accepted;

        for (var index = 0; index <= limit; index++)
        {
            if (spoofForwardedAddress)
            {
                fixture.Client.DefaultRequestHeaders.Remove(
                    "X-Forwarded-For");

                fixture.Client.DefaultRequestHeaders.Add(
                    "X-Forwarded-For",
                    $"192.0.2.{index + 1}");
            }

            using var response =
                await fixture.PostWithCsrfAsync(
                    endpoint, csrf, body);

            if (index < limit)
            {
                Assert.Equal(expected, response.StatusCode);
                continue;
            }

            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                response.StatusCode);

            Assert.True(
                response.Headers.CacheControl?.NoStore == true);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            Assert.Contains(
                "Too many requests",
                responseBody);

            Assert.DoesNotContain(
                AccountRegistrationHttpTestHelper.Password,
                responseBody);

            Assert.DoesNotContain(
                test.Email,
                responseBody);
        }
    }
}

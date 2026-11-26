using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeHttpRateLimitTests
{
    [Theory]
    [InlineData(RequestEndpoint, 3)]
    [InlineData(ConfirmEndpoint, 5)]
    public async Task ExceedingAllowance_IsRateLimited(
        string endpoint,
        int permitLimit)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-rate-limit");

        var csrf = await LoginAsync(fixture, user.Email!);

        for (var attempt = 0; attempt < permitLimit; attempt++)
        {
            using var response =
                await fixture.PostWithCsrfAsync(
                    endpoint,
                    csrf,
                    CreateInvalidBody(endpoint, user.Email!));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        using var blocked =
            await fixture.PostWithCsrfAsync(
                endpoint,
                csrf,
                CreateInvalidBody(endpoint, user.Email!));

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            blocked.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var other = await fixture.CreateUserAsync(
            "email-http-rate-limit-other");

        var otherCsrf = await LoginAsync(
            fixture, other.Email!);

        using var independent =
            await fixture.PostWithCsrfAsync(
                endpoint,
                otherCsrf,
                CreateInvalidBody(endpoint, other.Email!));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            independent.StatusCode);
    }

    private static object CreateInvalidBody(
        string endpoint,
        string currentEmail)
    {
        if (endpoint == RequestEndpoint)
        {
            return CreateRequest(currentEmail);
        }

        return new
        {
            RequestId = Guid.NewGuid().ToString(),
            Token = "invalid-verification-token"
        };
    }
}

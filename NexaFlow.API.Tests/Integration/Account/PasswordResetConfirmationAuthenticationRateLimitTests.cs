using System.Net;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationAuthenticationRateLimitTests
{
    [Fact]
    public async Task AnonymousAndAuthenticatedAttempts_ShareIpBudget()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-shared-budget");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 5; index++)
        {
            using var rejected = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                CreateDto(request.Id, "invalid-token"));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                rejected.StatusCode);
        }

        csrf = await AccountEmailChangeHttpTestHelper.LoginAsync(
            fixture, user.Email!);

        for (var index = 0; index < 5; index++)
        {
            using var rejected = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                CreateDto(request.Id, "invalid-token"));

            Assert.Equal(
                HttpStatusCode.BadRequest,
                rejected.StatusCode);
        }

        using var limited = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            CreateDto(request.Id, token));

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limited.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpRateLimitIsolationTests
{
    [Fact]
    public async Task SubmissionLimit_DoesNotBlockOtherOperations()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;
        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 5; index++)
        {
            using var response =
                await fixture.PostWithCsrfAsync(
                    AccountRegistrationHttpTestHelper.RegisterEndpoint,
                    csrf,
                    test.CreateRequest());

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        using var limited =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                test.CreateRequest());

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limited.StatusCode);

        using var resend =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.ResendEndpoint,
                csrf,
                new { Email = test.Email });

        Assert.Equal(
            HttpStatusCode.Accepted,
            resend.StatusCode);

        using var confirmation =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.ConfirmEndpoint,
                csrf,
                AccountRegistrationHttpRequestBodies.Create(
                    test, "confirm"));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            confirmation.StatusCode);

        var user = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);

        Assert.Equal(
            1,
            await fixture.Db.PendingAccountRegistrations
                .CountAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));
    }
}

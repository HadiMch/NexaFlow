using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpResendEnumerationTests
{
    [Fact]
    public async Task UnknownAndConfirmedAccounts_ReturnSameResponse()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var existing = await fixture.CreateUserAsync(
            "registration-resend-confirmed");

        var csrf = await fixture.GetCsrfAsync();

        using var unknown = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ResendEndpoint,
            csrf,
            new { Email = test.Email });

        using var confirmed = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ResendEndpoint,
            csrf,
            new { Email = existing.Email });

        Assert.Equal(
            HttpStatusCode.Accepted,
            unknown.StatusCode);

        Assert.Equal(
            HttpStatusCode.Accepted,
            confirmed.StatusCode);

        Assert.Equal(
            await unknown.Content.ReadAsStringAsync(),
            await confirmed.Content.ReadAsStringAsync());

        Assert.False(await fixture.Db.Users
            .AnyAsync(item => item.Email == test.Email));

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item => item.UserId == existing.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

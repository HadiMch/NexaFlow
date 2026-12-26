using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpEnumerationTests
{
    [Fact]
    public async Task ExistingConfirmedAccount_ReturnsGenericAcceptance()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var existing = await fixture.CreateUserAsync(
            "registration-existing-confirmed");

        var originalHash = existing.PasswordHash;
        var originalStamp = existing.SecurityStamp;

        var csrf = await fixture.GetCsrfAsync();

        var request = test.CreateRequest();
        request.Email = existing.Email!;

        using var existingResponse =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                request);

        using var newResponse =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                test.CreateRequest());

        Assert.Equal(
            HttpStatusCode.Accepted,
            existingResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.Accepted,
            newResponse.StatusCode);

        Assert.Equal(
            await existingResponse.Content.ReadAsStringAsync(),
            await newResponse.Content.ReadAsStringAsync());

        var stored =
            await fixture.ReloadUserAsync(existing.Id);

        Assert.True(stored.EmailConfirmed);
        Assert.Equal(originalHash, stored.PasswordHash);
        Assert.Equal(originalStamp, stored.SecurityStamp);

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.UserId == existing.Id));

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.UserId == existing.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpCsrfTests
{
    [Theory]
    [InlineData("register", false)]
    [InlineData("register", true)]
    [InlineData("confirm", false)]
    [InlineData("confirm", true)]
    [InlineData("resend", false)]
    [InlineData("resend", true)]
    public async Task InvalidCsrf_IsRejected(
        string operation,
        bool includeInvalidToken)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var endpoint =
            AccountRegistrationHttpRequestBodies.Endpoint(
                operation);

        var body =
            AccountRegistrationHttpRequestBodies.Create(
                test, operation);

        await fixture.GetCsrfAsync();

        using var response = includeInvalidToken
            ? await fixture.PostWithCsrfAsync(
                endpoint,
                "invalid-csrf-token",
                body)
            : await fixture.Client.PostAsJsonAsync(
                endpoint, body);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        Assert.Contains(
            "Invalid or missing CSRF token.",
            await response.Content.ReadAsStringAsync());

        Assert.False(await fixture.Db.Users
            .AnyAsync(item => item.Email == test.Email));

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item => item.Email == test.Email));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

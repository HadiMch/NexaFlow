using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpCsrfBindingTests
{
    [Theory]
    [InlineData("register")]
    [InlineData("confirm")]
    [InlineData("resend")]
    public async Task TokenWithoutMatchingCookie_IsRejected(
        string operation)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var csrf = await fixture.GetCsrfAsync();

        using var client =
            fixture.CreateCookieReplayClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            AccountRegistrationHttpRequestBodies.Endpoint(
                operation));

        request.Headers.Add("X-CSRF-TOKEN", csrf);

        request.Content = JsonContent.Create(
            AccountRegistrationHttpRequestBodies.Create(
                test, operation));

        using var response =
            await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Contains(
            "Invalid or missing CSRF token.",
            await response.Content.ReadAsStringAsync());

        Assert.False(await fixture.Db.Users
            .AnyAsync(item => item.Email == test.Email));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

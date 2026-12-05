using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpAvailabilityTests
{
    [Theory]
    [InlineData("register")]
    [InlineData("confirm")]
    [InlineData("resend")]
    public async Task DisabledEndpoint_Returns503(
        string operation)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper(
                enabled: false);

        var fixture = test.Fixture;

        var csrf = await fixture.GetCsrfAsync();

        var endpoint = operation == "register"
            ? AccountRegistrationHttpTestHelper.RegisterEndpoint
            : AccountRegistrationHttpTestHelper.RegisterEndpoint +
                "/" + operation;

        object request = operation switch
        {
            "register" => test.CreateRequest(),

            "confirm" => new
            {
                RequestId = Guid.NewGuid(),
                Token = "synthetic-verification-token",
                Password =
                    AccountRegistrationHttpTestHelper.Password
            },

            "resend" => new
            {
                Email = test.Email
            },

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };

        using var response =
            await fixture.PostWithCsrfAsync(
                endpoint, csrf, request);

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        Assert.Contains(
            "Account registration is currently unavailable.",
            await response.Content.ReadAsStringAsync());

        Assert.False(await fixture.Db.Users
            .AnyAsync(item =>
                item.Email == test.Email));
    }
}

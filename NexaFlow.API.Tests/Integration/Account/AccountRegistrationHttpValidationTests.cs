using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpValidationTests
{
    [Theory]
    [InlineData("email")]
    [InlineData("short-password")]
    [InlineData("long-password")]
    [InlineData("password-mismatch")]
    [InlineData("invalid-workspace")]
    [InlineData("long-workspace")]
    public async Task InvalidRegistration_IsRejected(
        string reason)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var request = test.CreateRequest();

        switch (reason)
        {
            case "email":
                request.Email = "invalid-email";
                break;

            case "short-password":
                request.Password = "Short1!";
                request.ConfirmPassword = request.Password;
                break;

            case "long-password":
                request.Password =
                    new string('A', 129) + "123!";
                request.ConfirmPassword = request.Password;
                break;

            case "password-mismatch":
                request.ConfirmPassword =
                    "Different-password-123!";
                break;

            case "invalid-workspace":
                request.WorkspaceName = "Invalid\nWorkspace";
                break;

            case "long-workspace":
                request.WorkspaceName =
                    new string('W', 121);
                break;
        }

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.False(await fixture.Db.Users
            .AnyAsync(item =>
                item.Email == test.Email ||
                item.Email == request.Email));

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item => item.Email == test.Email));

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(
            response.Headers.Contains("Set-Cookie"));
    }
}

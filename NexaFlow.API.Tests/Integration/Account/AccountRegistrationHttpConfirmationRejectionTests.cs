using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpConfirmationRejectionTests
{
    [Theory]
    [InlineData("token")]
    [InlineData("password")]
    [InlineData("request-id")]
    [InlineData("csrf")]
    public async Task InvalidConfirmation_PreservesRegistration(
        string reason)
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var originalId = confirmation.RequestId;

        var original = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var csrf = await fixture.GetCsrfAsync();

        switch (reason)
        {
            case "token":
                confirmation.Token =
                    new string('A', 43);
                break;

            case "password":
                confirmation.Password =
                    "Incorrect-synthetic-password-456!";
                break;

            case "request-id":
                confirmation.RequestId = Guid.NewGuid();
                break;

            case "csrf":
                csrf = "invalid-csrf-token";
                break;
        }

        using var response = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ConfirmEndpoint,
            csrf,
            confirmation);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var stored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.False(stored.EmailConfirmed);

        Assert.Equal(
            original.PasswordHash,
            stored.PasswordHash);

        Assert.Equal(
            original.SecurityStamp,
            stored.SecurityStamp);

        var registration =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item => item.Id == originalId);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == stored.Id));

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item => item.UserId == stored.Id));

        Assert.False(response.Headers.Contains("Set-Cookie"));
    }
}

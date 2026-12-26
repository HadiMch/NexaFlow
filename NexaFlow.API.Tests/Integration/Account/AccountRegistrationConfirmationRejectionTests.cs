using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationRejectionTests
{
    [Theory]
    [InlineData("wrong-token")]
    [InlineData("malformed-token")]
    [InlineData("wrong-password")]
    [InlineData("weak-password")]
    [InlineData("wrong-request")]
    [InlineData("empty-request")]
    public async Task InvalidConfirmation_DoesNotActivateAccount(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var registrationId = request.RequestId;

        var before = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        switch (reason)
        {
            case "wrong-token":
                request.Token = test.Tokens.GenerateToken();
                break;

            case "malformed-token":
                request.Token = "invalid-token";
                break;

            case "wrong-password":
                request.Password =
                    "Wrong-registration-password-456!";
                break;

            case "weak-password":
                request.Password = "weak";
                break;

            case "wrong-request":
                request.RequestId = Guid.NewGuid();
                break;

            case "empty-request":
                request.RequestId = Guid.Empty;
                break;
        }

        Assert.Equal(
            AccountRegistrationConfirmationStatus.InvalidVerification,
            await test.CreateConfirmation().ConfirmAsync(request));

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == before.Id);

        Assert.False(user.EmailConfirmed);
        Assert.Equal(before.SecurityStamp, user.SecurityStamp);
        Assert.Equal(before.PasswordHash, user.PasswordHash);

        var registration = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Id == registrationId);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        var delivery = await test.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.RegistrationId == registrationId);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            delivery.Status);

        Assert.NotNull(delivery.ProtectedToken);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}

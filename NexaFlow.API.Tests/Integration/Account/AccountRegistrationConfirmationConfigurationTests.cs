using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationConfigurationTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledConfirmation_LeavesAccountUnverified(
        bool registrationEnabled,
        bool deliveryEnabled)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        test.Settings.Enabled = registrationEnabled;
        test.DeliverySettings.Enabled = deliveryEnabled;

        Assert.Equal(
            AccountRegistrationConfirmationStatus.Unavailable,
            await test.CreateConfirmation()
                .ConfirmAsync(request));

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);

        var registration = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == request.RequestId);

        Assert.Null(registration.ConsumedAt);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));
    }
}

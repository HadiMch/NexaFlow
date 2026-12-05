using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupEligibilityTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(-1, false)]
    public async Task RetentionBoundary_IsEnforced(
        int secondsAfterCutoff,
        bool expected)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt
            .AddHours(
                test.Settings.UnverifiedAccountRetentionHours)
            .AddSeconds(secondsAfterCutoff);

        var eligible = await AccountRegistrationCleanupEligibility
            .Query(
                test.Db,
                now,
                test.Settings.UnverifiedAccountRetentionHours)
            .AnyAsync(item => item.Id == user.Id);

        Assert.Equal(expected, eligible);

        Assert.True(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.Id == confirmation.RequestId));
    }
}

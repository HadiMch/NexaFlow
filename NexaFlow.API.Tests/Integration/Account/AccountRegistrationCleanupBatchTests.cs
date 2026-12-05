using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupBatchTests
{
    [Fact]
    public async Task BatchLimit_IsEnforcedAcrossEligibleAccounts()
    {
        await using var first =
            new AccountRegistrationSubmissionTestHelper();

        await using var second =
            new AccountRegistrationSubmissionTestHelper();

        await first.SubmitAndCreateConfirmationAsync();
        await second.SubmitAndCreateConfirmationAsync();

        var emails = new[] { first.Email, second.Email };

        var users = await first.Db.Users
            .AsNoTracking()
            .Where(item => emails.Contains(item.Email!))
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync();

        Assert.Equal(2, users.Count);

        var now = users.Max(item => item.CreatedAt)
            .AddHours(
                first.Settings.UnverifiedAccountRetentionHours + 1);

        first.DeliverySettings.BatchSize = 1;

        var service = first.CreateCleanup(now);

        Assert.Equal(1, await service.DeleteExpiredAsync());

        Assert.False(await first.Db.Users
            .AnyAsync(item => item.Id == users[0].Id));

        Assert.True(await first.Db.Users
            .AnyAsync(item => item.Id == users[1].Id));

        Assert.Equal(1, await service.DeleteExpiredAsync());

        Assert.False(await first.Db.Users
            .AnyAsync(item => item.Id == users[1].Id));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledCleanup_DoesNotDeleteAccounts(
        bool registrationEnabled,
        bool deliveryEnabled)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        test.Settings.Enabled = registrationEnabled;
        test.DeliverySettings.Enabled = deliveryEnabled;

        Assert.Equal(0,
            await test.CreateCleanup(now)
                .DeleteExpiredAsync());

        Assert.True(await test.Db.Users
            .AnyAsync(item => item.Id == user.Id));
    }
}

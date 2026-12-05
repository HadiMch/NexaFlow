using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupLeaseProtectionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeliveryLease_DeterminesCleanupEligibility(
        bool activeLease)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        var delivery =
            await test.Db.AccountRegistrationDeliveries
                .SingleAsync(item =>
                    item.RegistrationId == confirmation.RequestId);

        delivery.Status =
            AccountRegistrationDeliveryStatus.Processing;

        delivery.AttemptCount = 1;
        delivery.LastAttemptAt = now.AddMinutes(-1);
        delivery.LeaseId = Guid.NewGuid();

        delivery.LeaseExpiresAt = activeLease
            ? now.AddMinutes(2)
            : now;

        delivery.ConcurrencyStamp = Guid.NewGuid();

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        var deleted = await test.CreateCleanup(now)
            .DeleteEligibleAccountAsync(user.Id);

        Assert.Equal(!activeLease, deleted);

        Assert.Equal(
            activeLease,
            await test.Db.Users.AnyAsync(
                item => item.Id == user.Id));

        Assert.Equal(
            activeLease,
            await test.Db.AccountRegistrationDeliveries
                .AnyAsync(item => item.Id == delivery.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}

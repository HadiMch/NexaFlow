using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupDeletionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AbandonedAccount_RemovesRegistrationAndDeliveries(
        bool withReplacement)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var original = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == confirmation.RequestId);

        if (withReplacement)
        {
            await test.CreateResend(
                    original.CreatedAt.AddMinutes(
                        test.Settings.ResendCooldownMinutes))
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    });
        }

        var registrationIds =
            await test.Db.PendingAccountRegistrations
                .Where(item => item.UserId == user.Id)
                .Select(item => item.Id)
                .ToListAsync();

        Assert.Equal(
            withReplacement ? 2 : 1,
            registrationIds.Count);

        var deliveryIds =
            await test.Db.AccountRegistrationDeliveries
                .Where(item =>
                    registrationIds.Contains(item.RegistrationId))
                .Select(item => item.Id)
                .ToListAsync();

        Assert.Equal(
            registrationIds.Count, deliveryIds.Count);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        var service = test.CreateCleanup(now);

        Assert.True(
            await service.DeleteEligibleAccountAsync(user.Id));

        Assert.False(await test.Db.Users
            .AnyAsync(item => item.Id == user.Id));

        Assert.False(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                registrationIds.Contains(item.Id)));

        Assert.False(await test.Db.AccountRegistrationDeliveries
            .AnyAsync(item =>
                deliveryIds.Contains(item.Id)));

        Assert.False(
            await service.DeleteEligibleAccountAsync(user.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
        Assert.Empty(test.Db.ChangeTracker.Entries());
    }
}

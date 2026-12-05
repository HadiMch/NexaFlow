using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupRollbackTests
{
    [Fact]
    public async Task CommitFailure_PreservesAccountAndRegistration()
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

        var delivery = await test.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.RegistrationId == original.Id);

        var interceptor =
            new AccountRegistrationCommitFailureInterceptor();

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                test.CreateCleanup(now, scope.Db)
                    .DeleteEligibleAccountAsync(user.Id));

        Assert.Equal(
            "Simulated registration commit failure.",
            exception.Message);

        Assert.Equal(1, interceptor.Failures);

        var stored = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.False(stored.EmailConfirmed);
        Assert.Equal(user.SecurityStamp, stored.SecurityStamp);
        Assert.Equal(user.PasswordHash, stored.PasswordHash);

        var registration =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == original.Id);

        Assert.Equal(original.TokenHash, registration.TokenHash);

        Assert.Equal(
            original.ConcurrencyStamp,
            registration.ConcurrencyStamp);

        var storedDelivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            delivery.ProtectedToken,
            storedDelivery.ProtectedToken);

        Assert.Equal(delivery.Status, storedDelivery.Status);

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());

        Assert.True(
            await test.CreateCleanup(now)
                .DeleteEligibleAccountAsync(user.Id));
    }
}

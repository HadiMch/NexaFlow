using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationCommitTests
{
    [Fact]
    public async Task CommitFailure_RollsBackAllConfirmationChanges()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var before = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var originalRequest =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == request.RequestId);

        var originalDelivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == request.RequestId);

        var interceptor =
            new AccountRegistrationCommitFailureInterceptor();

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                test.CreateConfirmation(scope.Db, scope.Users)
                    .ConfirmAsync(request));

        Assert.Equal(
            "Simulated registration commit failure.",
            exception.Message);

        Assert.Equal(1, interceptor.Failures);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == before.Id);

        Assert.False(user.EmailConfirmed);
        Assert.Equal(before.SecurityStamp, user.SecurityStamp);
        Assert.Equal(before.PasswordHash, user.PasswordHash);

        var registration =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == request.RequestId);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        Assert.Equal(
            originalRequest.ConcurrencyStamp,
            registration.ConcurrencyStamp);

        var delivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == originalDelivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            delivery.Status);

        Assert.Equal(
            originalDelivery.ProtectedToken,
            delivery.ProtectedToken);

        Assert.Equal(
            originalDelivery.ConcurrencyStamp,
            delivery.ConcurrencyStamp);

        Assert.Null(delivery.CancelledAt);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());
    }
}

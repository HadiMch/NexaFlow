using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationRollbackTests
{
    [Theory]
    [InlineData("identity")]
    [InlineData("workspace")]
    [InlineData("membership")]
    public async Task PersistenceFailure_RollsBackEntireConfirmation(
        string stage)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var before = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var originalRegistration =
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
            new AccountRegistrationConfirmationFailureInterceptor(
                stage);

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                test.CreateConfirmation(scope.Db, scope.Users)
                    .ConfirmAsync(request));

        Assert.Equal(
            "Simulated registration confirmation failure.",
            exception.Message);

        Assert.Equal(1, interceptor.Failures);

        var stored = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == before.Id);

        Assert.False(stored.EmailConfirmed);
        Assert.Equal(before.SecurityStamp, stored.SecurityStamp);
        Assert.Equal(before.PasswordHash, stored.PasswordHash);

        var registration =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == request.RequestId);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        Assert.Equal(
            originalRegistration.ConcurrencyStamp,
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

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == stored.Id));

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendRollbackTests
{
    [Theory]
    [InlineData("verification")]
    [InlineData("delivery")]
    [InlineData("commit")]
    public async Task ResendFailure_PreservesOriginalVerification(
        string stage)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        var originalDelivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == original.Id);

        IInterceptor interceptor = stage == "commit"
            ? new AccountRegistrationCommitFailureInterceptor()
            : new AccountRegistrationSubmissionFailureInterceptor(
                stage);

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var now = original.CreatedAt.AddMinutes(
            test.Settings.ResendCooldownMinutes);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateResend(now, scope.Db, scope.Users)
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    }));

        var stored = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item =>
                    item.UserId == original.UserId)
                .ToListAsync());

        Assert.Equal(original.Id, stored.Id);
        Assert.Equal(original.TokenHash, stored.TokenHash);
        Assert.Equal(original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        var delivery = Assert.Single(
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .Where(item =>
                    item.Registration.UserId == original.UserId)
                .ToListAsync());

        Assert.Equal(originalDelivery.Id, delivery.Id);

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
        Assert.Null(delivery.LeaseId);

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendConcurrencyTests
{
    [Fact]
    public async Task ConcurrentResends_CreateOnlyOneReplacement()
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

        var now = original.CreatedAt.AddMinutes(
            test.Settings.ResendCooldownMinutes);

        var interceptor =
            new AccountRegistrationConfirmationConcurrencyInterceptor();

        await using var first =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        await using var second =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var firstTask = test.CreateResend(
                now, first.Db, first.Users)
            .ResendAsync(
                new ResendRegistrationVerificationDto
                {
                    Email = test.Email
                },
                timeout.Token);

        var secondTask = test.CreateResend(
                now, second.Db, second.Users)
            .ResendAsync(
                new ResendRegistrationVerificationDto
                {
                    Email = test.Email.ToUpperInvariant()
                },
                timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, interceptor.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.All(results, result =>
            Assert.Equal(
                AccountRegistrationResendStatus.Accepted,
                result));

        var requests =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item =>
                    item.UserId == original.UserId)
                .ToListAsync();

        Assert.Equal(2, requests.Count);

        var previous = Assert.Single(requests,
            item => item.Id == original.Id);

        Assert.Equal(now, previous.CancelledAt);

        var replacement = Assert.Single(requests,
            item => item.CancelledAt == null &&
                    item.ConsumedAt == null);

        Assert.NotEqual(original.Id, replacement.Id);
        Assert.NotEqual(original.TokenHash,
            replacement.TokenHash);

        Assert.Equal(original.WorkspaceName,
            replacement.WorkspaceName);

        var deliveries =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .Where(item =>
                    item.Registration.UserId == original.UserId)
                .ToListAsync();

        Assert.Equal(2, deliveries.Count);

        var oldDelivery = Assert.Single(deliveries,
            item => item.RegistrationId == original.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Cancelled,
            oldDelivery.Status);

        Assert.Null(oldDelivery.ProtectedToken);

        var newDelivery = Assert.Single(deliveries,
            item => item.RegistrationId == replacement.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            newDelivery.Status);

        Assert.NotNull(newDelivery.ProtectedToken);

        Assert.Null(first.Db.Database.CurrentTransaction);
        Assert.Null(second.Db.Database.CurrentTransaction);

        Assert.Empty(first.Db.ChangeTracker.Entries());
        Assert.Empty(second.Db.ChangeTracker.Entries());
    }
}

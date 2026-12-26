using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorTests
{
    [Fact]
    public async Task EligibleDelivery_IsSentAndCompleted()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender();

        var processor = test.CreateProcessor(sender);

        var result = await processor.ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.Delivered,
            result);

        var message = Assert.Single(sender.Messages);

        var registration = await test.Queue.Fixture.Db
            .PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == seeded.Delivery.RegistrationId);

        Assert.Equal(registration.Email, message.ToAddress);

        Assert.Equal(
            "NexaFlow - Verify your email address",
            message.Subject);

        Assert.Contains(
            "/account/verify-registration",
            message.TextBody);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            AccountRegistrationDeliveryClaimTestHelper.Now,
            stored.DeliveredAt);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.NoDelivery,
            await processor.ProcessNextAsync());

        Assert.Single(sender.Messages);
    }

    [Fact]
    public async Task EmptyQueue_DoesNotSendEmail()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        await test.Queue.EnsureQueueIsolatedAsync();

        var sender = new TestEmailSender();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.NoDelivery,
            await test.CreateProcessor(sender).ProcessNextAsync());

        Assert.Empty(sender.Messages);
    }
}

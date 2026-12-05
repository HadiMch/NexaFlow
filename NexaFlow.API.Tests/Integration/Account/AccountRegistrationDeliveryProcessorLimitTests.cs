using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorLimitTests
{
    [Fact]
    public async Task FinalAttemptFailure_RemovesProtectedToken()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        test.Queue.Settings.MaxAttempts = 1;

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender
        {
            FailDelivery = true
        };

        var result = await test.CreateProcessor(sender)
            .ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.DeliveryFailed,
            result);

        Assert.Empty(sender.Messages);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.FailedAt);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task InsufficientLeaseBudget_PreventsSending()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        test.Queue.Settings.LeaseDurationSeconds = 30;

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender();

        var result = await test.CreateProcessor(sender)
            .ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.DeliveryFailed,
            result);

        Assert.Empty(sender.Messages);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);
    }
}

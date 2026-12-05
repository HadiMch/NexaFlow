using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorFailureTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SenderFailure_SchedulesRetry(
        bool cancelled)
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender
        {
            FailDelivery = !cancelled,
            CancelDelivery = cancelled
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
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(30),
            stored.NextAttemptAt);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.DeliveredAt);

        sender.FailDelivery = false;
        sender.CancelDelivery = false;

        result = await test.CreateProcessor(
                sender, stored.NextAttemptAt)
            .ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.Delivered,
            result);

        Assert.Single(sender.Messages);

        stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(2, stored.AttemptCount);
        Assert.Null(stored.ProtectedToken);
    }

    [Theory]
    [InlineData("tampered")]
    [InlineData("hash-mismatch")]
    [InlineData("wrong-registration")]
    public async Task InvalidToken_IsNeverSent(string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync(
            (registration, delivery, token) =>
            {
                switch (reason)
                {
                    case "tampered":
                        delivery.ProtectedToken = "invalid-ciphertext";
                        break;

                    case "hash-mismatch":
                        registration.TokenHash =
                            test.Tokens.HashToken(
                                test.Tokens.GenerateToken());
                        break;

                    case "wrong-registration":
                        delivery.ProtectedToken =
                            test.Protector.Protect(
                                Guid.NewGuid(), token);
                        break;
                }
            });

        var sender = new TestEmailSender();

        var result = await test.CreateProcessor(sender)
            .ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult
                .InvalidProtectedToken,
            result);

        Assert.Empty(sender.Messages);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.NotNull(stored.FailedAt);
        Assert.Null(stored.DeliveredAt);
    }
}

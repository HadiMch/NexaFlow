using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryReconciliationTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("security-stamp")]
    public async Task IneligiblePendingDelivery_IsCancelled(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            configure: (user, registration, delivery) =>
            {
                switch (reason)
                {
                    case "expired":
                        registration.ExpiresAt = now;
                        break;

                    case "consumed":
                        registration.ConsumedAt = now;
                        break;

                    case "cancelled":
                        registration.CancelledAt = now;
                        break;

                    case "confirmed":
                        user.EmailConfirmed = true;
                        break;

                    case "inactive":
                        user.IsActive = false;
                        break;

                    case "security-stamp":
                        user.SecurityStamp = Guid.NewGuid().ToString();
                        break;
                }
            });

        Assert.Equal(1, await test.CreateReconciliation()
            .ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Cancelled,
            stored.Status);

        Assert.Equal(now, stored.CancelledAt);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.FailedAt);

        Assert.Equal(0, await test.CreateReconciliation()
            .ReconcileAsync());
    }

    [Fact]
    public async Task EligibleDelivery_IsNotModified()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        Assert.Equal(0, await test.CreateReconciliation()
            .ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
    }

    [Fact]
    public async Task ActiveProcessingDelivery_IsNotModified()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var before = await test.ReloadAsync(item.Id);

        Assert.Equal(0, await test.CreateReconciliation()
            .ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(before.Status, stored.Status);
        Assert.Equal(before.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(before.LeaseId, stored.LeaseId);
        Assert.Equal(before.ProtectedToken, stored.ProtectedToken);
    }
}

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimOrderingTests
{
    [Fact]
    public async Task EarliestDueDelivery_IsClaimedFirst()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var latest = await test.SeedAsync(dueOffset: -10);
        var earliest = await test.SeedAsync(dueOffset: -30);
        var middle = await test.SeedAsync(dueOffset: -20);

        var service = test.CreateService();

        Assert.Equal(earliest.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Equal(middle.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Equal(latest.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task EqualDueTime_OldestCreationWins()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var newest = await test.SeedAsync(createdOffset: -300);
        var oldest = await test.SeedAsync(createdOffset: -600);

        var service = test.CreateService();

        Assert.Equal(oldest.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Equal(newest.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task EqualTimestamps_LowestIdWins()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var lower = Guid.Parse(
            "10000000-0000-0000-0000-000000000001");

        var higher = Guid.Parse(
            "20000000-0000-0000-0000-000000000001");

        await test.SeedAsync(id: higher);
        await test.SeedAsync(id: lower);

        var service = test.CreateService();

        Assert.Equal(lower,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Equal(higher,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task ExactDueTime_IsEligible()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var future = await test.SeedAsync(dueOffset: 1);
        var due = await test.SeedAsync(dueOffset: 0);

        var service = test.CreateService();

        Assert.Equal(due.Id,
            (await service.ClaimNextAsync())?.DeliveryId);

        Assert.Null(await service.ClaimNextAsync());

        var stored = await test.ReloadAsync(future.Id);

        Assert.Equal(future.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
    }
}

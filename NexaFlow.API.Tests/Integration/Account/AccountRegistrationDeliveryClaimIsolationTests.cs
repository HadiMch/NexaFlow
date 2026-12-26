using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimIsolationTests
{
    [Fact]
    public async Task IneligibleDeliveries_DoNotBlockEligibleDelivery()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var excluded = new[]
        {
            await test.SeedAsync(
                dueOffset: -50,
                configure: (user, registration, delivery) =>
                    registration.ExpiresAt = now),

            await test.SeedAsync(
                dueOffset: -40,
                configure: (user, registration, delivery) =>
                    user.EmailConfirmed = true),

            await test.SeedAsync(
                dueOffset: -30,
                configure: (user, registration, delivery) =>
                    user.IsActive = false),

            await test.SeedAsync(
                dueOffset: -20,
                configure: (user, registration, delivery) =>
                    user.SecurityStamp = Guid.NewGuid().ToString()),

            await test.SeedAsync(
                dueOffset: -10,
                attempts: test.Settings.MaxAttempts),

            await test.SeedAsync(dueOffset: 1)
        };

        var eligible = await test.SeedAsync();

        var service = test.CreateService();

        var claim = await service.ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(eligible.Id, claim.DeliveryId);

        Assert.Null(await service.ClaimNextAsync());

        foreach (var item in excluded)
        {
            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(item.Status, stored.Status);
            Assert.Equal(item.AttemptCount, stored.AttemptCount);
            Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
            Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
            Assert.Equal(item.LeaseId, stored.LeaseId);
        }
    }
}

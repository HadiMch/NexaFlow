using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.RegistrationPersistenceTestHelper;
using static NexaFlow.API.Tests.Integration.Account.AccountRegistrationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountRegistrationDeliveryPersistenceTests
{
    [Fact]
    public async Task PendingDelivery_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-owner");
        var registration = CreateRequest(owner);

        var delivery = CreateDelivery(registration);

        fixture.Db.PendingAccountRegistrations.Add(registration);
        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.AccountRegistrationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(registration.Id, stored.RegistrationId);
        Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
        Assert.NotNull(stored.ProtectedToken);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.LastAttemptAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task ProcessingDelivery_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-processing");
        var registration = CreateRequest(owner);

        var delivery = CreateDelivery(registration);

        MarkProcessing(delivery);

        fixture.Db.PendingAccountRegistrations.Add(registration);
        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.AccountRegistrationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.LastAttemptAt);
        Assert.Equal(delivery.LeaseId, stored.LeaseId);
        Assert.NotNull(stored.LeaseExpiresAt);
        Assert.NotNull(stored.ProtectedToken);
    }

    [Fact]
    public async Task RemovingRegistration_RemovesDelivery()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-cascade");
        var registration = CreateRequest(owner);

        var delivery = CreateDelivery(registration);

        fixture.Db.PendingAccountRegistrations.Add(registration);
        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.PendingAccountRegistrations
            .Where(item => item.Id == registration.Id)
            .ExecuteDeleteAsync();

        Assert.False(await fixture.Db.AccountRegistrationDeliveries
            .AnyAsync(item => item.Id == delivery.Id));
    }
}

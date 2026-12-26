using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountRegistrationDeliveryWriterTests
{
    [Fact]
    public async Task RegistrationAndDelivery_ArePersistedTogether()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-writer");
        var registration = CreateRequest(user);

        var helper = new AccountRegistrationDeliveryWriterTestHelper();
        var token = helper.AssignToken(registration);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        fixture.Db.PendingAccountRegistrations.Add(registration);

        var delivery = helper.CreateWriter(fixture.Db)
            .Enqueue(registration, token);

        await fixture.Db.SaveChangesAsync();
        await transaction.CommitAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.AccountRegistrationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(registration.Id, stored.RegistrationId);
        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.NotNull(stored.ProtectedToken);
        Assert.NotEqual(token, stored.ProtectedToken);
        Assert.DoesNotContain(token, stored.ProtectedToken!);

        Assert.True(helper.Protector.TryUnprotect(
            registration.Id,
            stored.ProtectedToken,
            out var recovered));

        Assert.Equal(token, recovered);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task Rollback_RemovesRegistrationAndDelivery()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-rollback");
        var registration = CreateRequest(user);

        var helper = new AccountRegistrationDeliveryWriterTestHelper();
        var token = helper.AssignToken(registration);

        Guid deliveryId;

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            fixture.Db.PendingAccountRegistrations.Add(registration);

            var delivery = helper.CreateWriter(fixture.Db)
                .Enqueue(registration, token);

            deliveryId = delivery.Id;

            await fixture.Db.SaveChangesAsync();
            await transaction.RollbackAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item => item.Id == registration.Id));

        Assert.False(await fixture.Db.AccountRegistrationDeliveries
            .AnyAsync(item => item.Id == deliveryId));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-no-tx");
        var registration = CreateRequest(user);

        var helper = new AccountRegistrationDeliveryWriterTestHelper();
        var token = helper.AssignToken(registration);

        Assert.Throws<InvalidOperationException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(registration, token));

        Assert.False(fixture.Db.ChangeTracker.HasChanges());
        Assert.Empty(fixture.EmailSender.Messages);
    }
}

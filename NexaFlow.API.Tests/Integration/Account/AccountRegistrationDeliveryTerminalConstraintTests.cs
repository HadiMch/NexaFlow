using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account.RegistrationPersistenceTestHelper;
using static NexaFlow.API.Tests.Integration.Account.AccountRegistrationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountRegistrationDeliveryTerminalConstraintTests
{
    [Theory]
    [InlineData(AccountRegistrationDeliveryStatus.Delivered)]
    [InlineData(AccountRegistrationDeliveryStatus.Failed)]
    [InlineData(AccountRegistrationDeliveryStatus.Cancelled)]
    public async Task TerminalDelivery_CannotRetainEncryptedToken(
        AccountRegistrationDeliveryStatus status)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-token-retention");
        var registration = CreateRequest(owner);

        var delivery = CreateDelivery(registration);

        MarkProcessing(delivery);

        delivery.Status = status;
        delivery.LeaseId = null;
        delivery.LeaseExpiresAt = null;

        var now = delivery.CreatedAt.AddSeconds(10);

        switch (status)
        {
            case AccountRegistrationDeliveryStatus.Delivered:
                delivery.DeliveredAt = now;
                break;

            case AccountRegistrationDeliveryStatus.Failed:
                delivery.FailedAt = now;
                break;

            case AccountRegistrationDeliveryStatus.Cancelled:
                delivery.CancelledAt = now;
                break;
        }

        fixture.Db.PendingAccountRegistrations.Add(registration);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            "CK_AccountRegistrationDeliveries_ProtectedToken",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();
    }

    [Theory]
    [InlineData(AccountRegistrationDeliveryStatus.Delivered, "DeliveredAt")]
    [InlineData(AccountRegistrationDeliveryStatus.Failed, "FailedAt")]
    [InlineData(AccountRegistrationDeliveryStatus.Cancelled, "CancelledAt")]
    public async Task TerminalDelivery_RequiresTerminalTimestamp(
        AccountRegistrationDeliveryStatus status,
        string constraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-timestamp");
        var registration = CreateRequest(owner);

        var delivery = CreateDelivery(registration);

        MarkProcessing(delivery);

        delivery.Status = status;
        delivery.ProtectedToken = null;
        delivery.LeaseId = null;
        delivery.LeaseExpiresAt = null;

        fixture.Db.PendingAccountRegistrations.Add(registration);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            $"CK_AccountRegistrationDeliveries_{constraint}",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();
    }
}

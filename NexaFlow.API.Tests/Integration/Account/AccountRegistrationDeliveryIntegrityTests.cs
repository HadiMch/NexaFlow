using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;
using static NexaFlow.API.Tests.Integration.Account
    .AccountRegistrationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountRegistrationDeliveryIntegrityTests
{
    [Fact]
    public async Task DuplicateDelivery_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "registration-delivery-duplicate");

        var registration = CreateRequest(user);
        var first = CreateDelivery(registration);

        fixture.Db.PendingAccountRegistrations.Add(registration);
        fixture.Db.AccountRegistrationDeliveries.Add(first);

        await fixture.Db.SaveChangesAsync();

        var second = CreateDelivery(registration);

        fixture.Db.AccountRegistrationDeliveries.Add(second);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            error.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_AccountRegistrationDeliveries_RegistrationId",
            postgres.ConstraintName);
    }

    [Fact]
    public async Task UnknownRegistration_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "registration-delivery-unknown");

        var registration = CreateRequest(user);
        var delivery = CreateDelivery(registration);

        delivery.RegistrationId = Guid.NewGuid();

        fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            error.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgres.SqlState);
    }
}

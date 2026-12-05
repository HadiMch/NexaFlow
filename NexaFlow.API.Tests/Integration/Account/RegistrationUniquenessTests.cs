using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class RegistrationUniquenessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DuplicateActiveUser_IsRejected(bool expired)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-duplicate");
        var first = CreateRequest(user);

        if (expired)
        {
            first.CreatedAt = first.CreatedAt.AddHours(-2);
            first.ExpiresAt = first.CreatedAt.AddMinutes(30);
        }

        fixture.Db.PendingAccountRegistrations.Add(first);
        await fixture.Db.SaveChangesAsync();

        var second = CreateRequest(user);

        // Isolate the active-user constraint.
        second.NormalizedEmail += ".OTHER";

        fixture.Db.PendingAccountRegistrations.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal(
            "UX_PendingAccountRegistrations_ActiveUser",
            postgres.ConstraintName);
    }

    [Fact]
    public async Task DuplicateNormalizedEmail_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var firstUser = await fixture.CreateUserAsync("registration-email-one");
        var secondUser = await fixture.CreateUserAsync("registration-email-two");

        var first = CreateRequest(firstUser);
        var second = CreateRequest(secondUser);

        second.NormalizedEmail = first.NormalizedEmail;

        fixture.Db.PendingAccountRegistrations.Add(first);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingAccountRegistrations.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);

        Assert.Equal(
            "UX_PendingAccountRegistrations_ActiveEmail",
            postgres.ConstraintName);
    }
}

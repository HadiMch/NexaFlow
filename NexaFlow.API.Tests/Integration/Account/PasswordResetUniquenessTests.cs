using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetUniquenessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExistingActiveRequest_PreventsSecondActiveRequest(
        bool expired)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-unique");

        var createdAt = expired
            ? DateTime.UtcNow.AddHours(-1)
            : DateTime.UtcNow;

        var original = CreateRequest(user, createdAt);

        fixture.Db.PendingPasswordResets.Add(original);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingPasswordResets.Add(CreateRequest(user));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_PendingPasswordResets_ActiveUser",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        var remaining = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(original.Id, remaining.Id);
    }
}

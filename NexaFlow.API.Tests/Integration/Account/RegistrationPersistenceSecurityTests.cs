using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class RegistrationPersistenceSecurityTests
{
    [Fact]
    public async Task UnknownUser_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-unknown");
        var request = CreateRequest(user);

        request.UserId = Guid.NewGuid().ToString();

        fixture.Db.PendingAccountRegistrations.Add(request);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgres.SqlState);
    }

    [Fact]
    public async Task DeletingAccount_RemovesRegistrationRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-cascade");
        var request = CreateRequest(user);

        fixture.Db.PendingAccountRegistrations.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var storedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.True(
            (await fixture.Users.DeleteAsync(storedUser)).Succeeded);

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AsNoTracking()
            .AnyAsync(item => item.Id == request.Id));
    }

    [Fact]
    public async Task StaleConcurrencyStamp_RejectsMutation()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-stale");
        var request = CreateRequest(user);

        fixture.Db.PendingAccountRegistrations.Add(request);
        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var independent = await db.PendingAccountRegistrations
            .SingleAsync(item => item.Id == request.Id);

        independent.CancelledAt =
            independent.CreatedAt.AddSeconds(1);

        independent.ConcurrencyStamp = Guid.NewGuid();

        await db.SaveChangesAsync();

        request.ConsumedAt = request.CreatedAt.AddSeconds(2);
        request.ConcurrencyStamp = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => fixture.Db.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingAccountRegistrations
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
    }
}

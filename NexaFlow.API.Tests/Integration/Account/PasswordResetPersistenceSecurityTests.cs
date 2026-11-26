using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetPersistenceSecurityTests
{
    [Fact]
    public async Task UnknownUser_IsRejectedByForeignKey()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-foreign-key");
        var request = CreateRequest(user);

        request.UserId = Guid.NewGuid().ToString();

        fixture.Db.PendingPasswordResets.Add(request);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgres.SqlState);

        fixture.Db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task DeletingAccount_CascadesToRecoveryRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cascade");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var storedUser = await fixture.ReloadUserAsync(user.Id);

        Assert.True(
            (await fixture.Users.DeleteAsync(storedUser)).Succeeded);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item => item.Id == request.Id));
    }

    [Fact]
    public async Task StaleConcurrencyStamp_RejectsModification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-stale");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var independentDb = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var independent = await independentDb.PendingPasswordResets
            .SingleAsync(item => item.Id == request.Id);

        independent.CancelledAt =
            independent.CreatedAt.AddSeconds(1);

        independent.ConcurrencyStamp = Guid.NewGuid();

        await independentDb.SaveChangesAsync();

        request.ConsumedAt = request.CreatedAt.AddSeconds(2);
        request.ConcurrencyStamp = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => fixture.Db.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
    }
}

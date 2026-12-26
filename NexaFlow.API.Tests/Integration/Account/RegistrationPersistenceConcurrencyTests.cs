using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class RegistrationPersistenceConcurrencyTests
{
    [Fact]
    public async Task ConcurrentInsertions_AllowOnlyOneActiveRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-concurrent");

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        firstDb.PendingAccountRegistrations.Add(CreateRequest(user));
        secondDb.PendingAccountRegistrations.Add(CreateRequest(user));

        var results = await Task.WhenAll(
            TrySaveAsync(firstDb),
            TrySaveAsync(secondDb));

        Assert.Equal(1, results.Count(result => result));
        Assert.Equal(1, results.Count(result => !result));

        Assert.Equal(
            1,
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .CountAsync(item => item.UserId == user.Id));
    }

    private static async Task<bool> TrySaveAsync(AppDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgres &&
                  postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
                  (postgres.ConstraintName ==
                       "UX_PendingAccountRegistrations_ActiveUser" ||
                   postgres.ConstraintName ==
                       "UX_PendingAccountRegistrations_ActiveEmail"))
        {
            return false;
        }
    }
}

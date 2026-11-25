using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailUniquenessTests
{
    [Fact]
    public async Task DuplicateNormalizedEmail_IsRejectedByDatabase()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var existingUser =
            await fixture.CreateUserAsync("email-unique");

        var duplicateUser = new ApplicationUser
        {
            UserName = $"duplicate-{Guid.NewGuid():N}",
            NormalizedUserName =
                $"DUPLICATE-{Guid.NewGuid():N}",
            Email = existingUser.Email,
            NormalizedEmail = existingUser.NormalizedEmail,
            EmailConfirmed = true,
            IsActive = true
        };

        fixture.Db.Users.Add(duplicateUser);

        try
        {
            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => fixture.Db.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.UniqueViolation,
                postgresException.SqlState);

            Assert.Equal(
                "EmailIndex",
                postgresException.ConstraintName);
        }
        finally
        {
            fixture.Db.ChangeTracker.Clear();

            await fixture.Db.Users
                .Where(user => user.Id == duplicateUser.Id)
                .ExecuteDeleteAsync();
        }
    }
}
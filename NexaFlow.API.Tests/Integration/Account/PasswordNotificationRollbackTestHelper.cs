using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordNotificationRollbackTestHelper
{
    internal static void AssertPersistenceFailure(
        DbUpdateException exception)
    {
        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            "CK_AccountSecurityNotifications_AttemptCount",
            postgres.ConstraintName);
    }

    internal static async Task AssertAccountUnchangedAsync(
        AuthenticationTestFixture fixture,
        string userId,
        string? originalHash,
        string? originalSecurityStamp,
        string? originalConcurrencyStamp)
    {
        var account = await fixture.ReloadUserAsync(userId);

        Assert.Equal(originalHash, account.PasswordHash);

        Assert.Equal(
            originalSecurityStamp,
            account.SecurityStamp);

        Assert.Equal(
            originalConcurrencyStamp,
            account.ConcurrencyStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account,
            AuthenticationTestFixture.Password));

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AsNoTracking()
            .AnyAsync(item => item.UserId == userId));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityEventConstraintTests
{
    [Theory]
    [InlineData("empty-id")]
    [InlineData("invalid-type")]
    [InlineData("empty-session-id")]
    [InlineData("negative-count")]
    [InlineData("missing-count")]
    [InlineData("unexpected-count")]
    [InlineData("missing-lockout-end")]
    [InlineData("unexpected-lockout-end")]
    public async Task Database_RejectsInvalidSecurityEvent(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-constraint");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = new AccountSecurityEvent
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Type = AccountSecurityEventType.SignInSucceeded,
            OccurredAt = DateTime.UtcNow
        };

        switch (scenario)
        {
            case "empty-id":
                item.Id = Guid.Empty;
                break;

            case "invalid-type":
                item.Type = (AccountSecurityEventType)999;
                break;

            case "empty-session-id":
                item.SessionId = Guid.Empty;
                break;

            case "negative-count":
                item.Type =
                    AccountSecurityEventType.OtherSessionsRevoked;
                item.AffectedSessionCount = -1;
                break;

            case "missing-count":
                item.Type =
                    AccountSecurityEventType.OtherSessionsRevoked;
                break;

            case "unexpected-count":
                item.AffectedSessionCount = 1;
                break;

            case "missing-lockout-end":
                item.Type = AccountSecurityEventType.AccountLocked;
                break;

            case "unexpected-lockout-end":
                item.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported constraint scenario.");
        }

        db.AccountSecurityEvents.Add(item);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);
    }

    [Fact]
    public async Task Database_RejectsDuplicateLockoutPeriod()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("duplicate-lockout");

        var lockoutEnd = DateTimeOffset.UtcNow
            .AddMinutes(15);

        var first = new AccountSecurityEvent
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Type = AccountSecurityEventType.AccountLocked,
            OccurredAt = DateTime.UtcNow,
            LockoutEnd = lockoutEnd
        };

        var second = new AccountSecurityEvent
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Type = AccountSecurityEventType.AccountLocked,
            OccurredAt = DateTime.UtcNow,
            LockoutEnd = lockoutEnd
        };

        fixture.Db.AccountSecurityEvents.Add(first);
        fixture.Db.AccountSecurityEvents.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);
    }
}

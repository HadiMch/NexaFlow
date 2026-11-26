using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConstraintTests
{
    [Theory]
    [InlineData("expiration", "CK_PendingPasswordResets_Expiration")]
    [InlineData("terminal", "CK_PendingPasswordResets_TerminalState")]
    [InlineData("consumed-before", "CK_PendingPasswordResets_ConsumedAt")]
    [InlineData("consumed-expired", "CK_PendingPasswordResets_ConsumedAt")]
    [InlineData("cancelled-before", "CK_PendingPasswordResets_CancelledAt")]
    [InlineData("hash-short", "CK_PendingPasswordResets_TokenHash")]
    [InlineData("hash-invalid", "CK_PendingPasswordResets_TokenHash")]
    [InlineData("hash-lowercase", "CK_PendingPasswordResets_TokenHash")]
    [InlineData("empty-stamp", "CK_PendingPasswordResets_Identifiers")]
    public async Task InvalidRequest_IsRejectedByDatabase(
        string scenario,
        string expectedConstraint)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-constraint");
        var request = CreateRequest(user);

        switch (scenario)
        {
            case "expiration":
                request.ExpiresAt = request.CreatedAt;
                break;

            case "terminal":
                request.ConsumedAt = request.CreatedAt.AddSeconds(1);
                request.CancelledAt = request.CreatedAt.AddSeconds(2);
                break;

            case "consumed-before":
                request.ConsumedAt = request.CreatedAt.AddSeconds(-1);
                break;

            case "consumed-expired":
                request.ConsumedAt = request.ExpiresAt;
                break;

            case "cancelled-before":
                request.CancelledAt = request.CreatedAt.AddSeconds(-1);
                break;

            case "hash-short":
                request.TokenHash = "ABCD";
                break;

            case "hash-invalid":
                request.TokenHash = new string('Z', 64);
                break;

            case "hash-lowercase":
                request.TokenHash = new string('a', 64);
                break;

            case "empty-stamp":
                request.ConcurrencyStamp = Guid.Empty;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        fixture.Db.PendingPasswordResets.Add(request);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(expectedConstraint, postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.Id == request.Id));
    }
}

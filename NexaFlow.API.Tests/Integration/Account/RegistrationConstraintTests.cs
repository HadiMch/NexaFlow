using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class RegistrationConstraintTests
{
    [Theory]
    [InlineData("expiration", "Expiration")]
    [InlineData("terminal", "TerminalState")]
    [InlineData("consumed-before", "ConsumedAt")]
    [InlineData("consumed-expired", "ConsumedAt")]
    [InlineData("cancelled-before", "CancelledAt")]
    [InlineData("hash-short", "TokenHash")]
    [InlineData("hash-invalid", "TokenHash")]
    [InlineData("hash-lowercase", "TokenHash")]
    [InlineData("empty-stamp", "Identifiers")]
    [InlineData("empty-email", "RequiredValues")]
    [InlineData("empty-normalized-email", "RequiredValues")]
    [InlineData("empty-workspace", "RequiredValues")]
    [InlineData("empty-security-stamp", "RequiredValues")]
    public async Task InvalidRequest_IsRejected(
        string scenario,
        string constraint)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-constraint");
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

            case "empty-email":
                request.Email = "";
                break;

            case "empty-normalized-email":
                request.NormalizedEmail = "";
                break;

            case "empty-workspace":
                request.WorkspaceName = "   ";
                break;

            case "empty-security-stamp":
                request.SecurityStamp = "";
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        fixture.Db.PendingAccountRegistrations.Add(request);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.CheckViolation, postgres.SqlState);

        Assert.Equal(
            $"CK_PendingAccountRegistrations_{constraint}",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.PendingAccountRegistrations
            .AnyAsync(item => item.Id == request.Id));
    }
}

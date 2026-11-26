using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed partial class AccountSecurityNotificationOutboxWriterTests
{
    [Theory]
    [InlineData("empty-event")]
    [InlineData("empty-user")]
    [InlineData("whitespace-user")]
    [InlineData("oversized-user")]
    [InlineData("invalid-email")]
    [InlineData("email-header-injection")]
    public async Task InvalidRequest_IsRejected(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        switch (scenario)
        {
            case "empty-event":
                request.Id = Guid.Empty;
                break;

            case "empty-user":
                request.UserId = string.Empty;
                break;

            case "whitespace-user":
                request.UserId = " ";
                break;

            case "oversized-user":
                request.UserId = new string('a', 451);
                break;

            case "invalid-email":
                request.OriginalEmail = "invalid-email";
                break;

            case "email-header-injection":
                request.OriginalEmail =
                    "user@example.com\r\nBcc: attacker@example.com";
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(scenario));
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = CreateWriter(fixture);

        await Assert.ThrowsAsync<ArgumentException>(
            () => writer.EnqueueEmailChangedAsync(
                request));

        Assert.False(
            fixture.Db.ChangeTracker
                .Entries<AccountSecurityNotification>()
                .Any());

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task NullRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = CreateWriter(fixture);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => writer.EnqueueEmailChangedAsync(
                null!));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task CancelledOperation_DoesNotEnqueueNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        var writer = CreateWriter(fixture);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => writer.EnqueueEmailChangedAsync(
                request,
                cancellation.Token));

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.EventId == request.Id));

        await transaction.RollbackAsync();
    }

    private static AccountSecurityNotificationOutboxWriter
        CreateWriter(AuthenticationTestFixture fixture)
    {
        return new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);
    }

    private static PendingEmailChange CreateRequest()
    {
        var now = DateTime.UtcNow;

        var newEmail =
            $"new-{Guid.NewGuid():N}@example.com";

        return new PendingEmailChange
        {
            Id = Guid.NewGuid(),

            UserId =
                $"outbox-test-{Guid.NewGuid():N}",

            OriginalEmail =
                $"original-{Guid.NewGuid():N}@example.com",

            NewEmail = newEmail,

            NormalizedNewEmail =
                newEmail.ToUpperInvariant(),

            TokenHash = new string('A', 64),

            CreatedAt = now,

            ExpiresAt = now.AddMinutes(30)
        };
    }

    private static async Task CleanupAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.AccountSecurityNotifications
            .Where(item => item.UserId == userId)
            .ExecuteDeleteAsync();
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return utcNow;
        }
    }
}

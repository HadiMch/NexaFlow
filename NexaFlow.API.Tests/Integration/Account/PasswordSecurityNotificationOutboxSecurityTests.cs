using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordSecurityNotificationOutboxSecurityTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingTransaction_IsRejected(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var writer = new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => EnqueueAsync(writer, reset));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidEventId_IsRejected(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentException>(
            () => EnqueueAsync(
                writer, reset, eventId: Guid.Empty));

        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HeaderInjection_IsRejected(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentException>(
            () => EnqueueAsync(
                writer,
                reset,
                email: "user@example.com\r\nBcc: attacker@example.com"));

        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelledOperation_IsRejected(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => EnqueueAsync(
                writer,
                reset,
                cancellationToken: cancellation.Token));

        await transaction.RollbackAsync();
    }

    private static Task<Guid> EnqueueAsync(
        AccountSecurityNotificationOutboxWriter writer,
        bool reset,
        Guid? eventId = null,
        string email = "security@example.com",
        CancellationToken cancellationToken = default)
    {
        var id = eventId ?? Guid.NewGuid();

        return reset
            ? writer.EnqueuePasswordResetAsync(
                new PendingPasswordReset
                {
                    Id = id,
                    UserId = "synthetic-user",
                    OriginalEmail = email
                },
                cancellationToken)
            : writer.EnqueuePasswordChangedAsync(
                id,
                "synthetic-user",
                email,
                cancellationToken);
    }
}

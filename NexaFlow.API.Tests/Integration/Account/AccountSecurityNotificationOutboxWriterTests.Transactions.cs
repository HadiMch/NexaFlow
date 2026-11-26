using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed partial class AccountSecurityNotificationOutboxWriterTests
{
    [Fact]
    public async Task TransactionRollback_RemovesNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        try
        {
            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = CreateWriter(fixture);

                await writer.EnqueueEmailChangedAsync(
                    request);

                Assert.True(
                    await fixture.Db.AccountSecurityNotifications
                        .AnyAsync(item =>
                            item.EventId == request.Id));

                await transaction.RollbackAsync();
            }

            fixture.Db.ChangeTracker.Clear();

            Assert.False(
                await fixture.Db.AccountSecurityNotifications
                    .AnyAsync(item =>
                        item.EventId == request.Id));
        }
        finally
        {
            await CleanupAsync(
                fixture,
                request.UserId);
        }
    }

    [Fact]
    public async Task UncommittedNotification_IsInvisibleToIndependentScope()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        try
        {
            using var independentScope =
                fixture.CreateIndependentScope();

            var independentDb =
                independentScope.ServiceProvider
                    .GetRequiredService<
                        NexaFlow.API.Data.AppDbContext>();

            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = CreateWriter(fixture);

                await writer.EnqueueEmailChangedAsync(
                    request);

                Assert.True(
                    await fixture.Db.AccountSecurityNotifications
                        .AnyAsync(item =>
                            item.EventId == request.Id));

                Assert.False(
                    await independentDb.AccountSecurityNotifications
                        .AnyAsync(item =>
                            item.EventId == request.Id));

                await transaction.CommitAsync();
            }

            Assert.True(
                await independentDb.AccountSecurityNotifications
                    .AnyAsync(item =>
                        item.EventId == request.Id));
        }
        finally
        {
            await CleanupAsync(
                fixture,
                request.UserId);
        }
    }

    [Fact]
    public async Task DuplicateEvent_IsRejectedByDatabase()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        try
        {
            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = CreateWriter(fixture);

                await writer.EnqueueEmailChangedAsync(
                    request);

                await transaction.CommitAsync();
            }

            fixture.Db.ChangeTracker.Clear();

            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = CreateWriter(fixture);

                var exception =
                    await Assert.ThrowsAsync<DbUpdateException>(
                        () => writer.EnqueueEmailChangedAsync(
                            request));

                var postgresException =
                    Assert.IsType<PostgresException>(
                        exception.InnerException);

                Assert.Equal(
                    PostgresErrorCodes.UniqueViolation,
                    postgresException.SqlState);

                Assert.Equal(
                    "UX_AccountSecurityNotifications_Type_EventId",
                    postgresException.ConstraintName);

                await transaction.RollbackAsync();
            }

            fixture.Db.ChangeTracker.Clear();

            Assert.Equal(
                1,
                await fixture.Db.AccountSecurityNotifications
                    .CountAsync(item =>
                        item.EventId == request.Id));
        }
        finally
        {
            await CleanupAsync(
                fixture,
                request.UserId);
        }
    }

    [Fact]
    public async Task Writer_UsesInjectedTimeProvider()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        var fixedTime = new DateTimeOffset(
            2026, 11, 25,
            12, 30, 0,
            TimeSpan.Zero);

        try
        {
            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = new
                    AccountSecurityNotificationOutboxWriter(
                        fixture.Db,
                        new FixedTimeProvider(fixedTime));

                var notificationId =
                    await writer.EnqueueEmailChangedAsync(
                        request);

                var notification = await fixture.Db
                    .AccountSecurityNotifications
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == notificationId);

                Assert.Equal(
                    fixedTime.UtcDateTime,
                    notification.CreatedAt);

                Assert.Equal(
                    fixedTime.UtcDateTime,
                    notification.NextAttemptAt);

                await transaction.RollbackAsync();
            }
        }
        finally
        {
            await CleanupAsync(
                fixture,
                request.UserId);
        }
    }
}

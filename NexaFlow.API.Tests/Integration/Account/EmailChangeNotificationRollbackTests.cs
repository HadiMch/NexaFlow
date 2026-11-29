using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeNotificationRollbackTests
{
    [Fact]
    public async Task OutboxPersistenceFailure_RollsBackEntireConfirmation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-persistence-rollback");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalNormalizedEmail = user.NormalizedEmail;
        var originalNormalizedUsername = user.NormalizedUserName;
        var originalSecurityStamp = user.SecurityStamp;
        var originalConcurrencyStamp = user.ConcurrencyStamp;
        var originalPasswordHash = user.PasswordHash;
        var originalEmailConfirmed = user.EmailConfirmed;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var now = DateTime.UtcNow;

        var conflictingNotification =
            new AccountSecurityNotification
            {
                UserId = user.Id,

                Type =
                    AccountSecurityNotificationType.EmailChanged,

                EventId = verification.Request.Id,

                RecipientEmail = originalEmail!,

                Status =
                    AccountSecurityNotificationStatus.Pending,

                CreatedAt = now,

                NextAttemptAt = now
            };

        fixture.Db.AccountSecurityNotifications
            .Add(conflictingNotification);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        using var confirmationScope =
            fixture.CreateIndependentScope();

        var confirmationDb =
            confirmationScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

        var service =
            confirmationScope.ServiceProvider
                .GetRequiredService<
                    EmailChangeConfirmationService>();

        var confirmation = CreateConfirmation(
            verification.Request.Id,
            verification.EncodedToken);

        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                () => service.ConfirmAsync(
                    user.Id,
                    confirmation));

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgresException.SqlState);

        Assert.Equal(
            "UX_AccountSecurityNotifications_Type_EventId",
            postgresException.ConstraintName);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.EmailChanged));

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        Assert.Equal(
            originalEmail,
            storedUser.Email);

        Assert.Equal(
            originalUsername,
            storedUser.UserName);

        Assert.Equal(
            originalNormalizedEmail,
            storedUser.NormalizedEmail);

        Assert.Equal(
            originalNormalizedUsername,
            storedUser.NormalizedUserName);

        Assert.Equal(
            originalSecurityStamp,
            storedUser.SecurityStamp);

        Assert.Equal(
            originalConcurrencyStamp,
            storedUser.ConcurrencyStamp);

        Assert.Equal(
            originalPasswordHash,
            storedUser.PasswordHash);

        Assert.Equal(
            originalEmailConfirmed,
            storedUser.EmailConfirmed);

        var storedRequest = await fixture.Db
            .PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        Assert.Null(storedRequest.ConsumedAt);

        Assert.Null(storedRequest.CancelledAt);

        Assert.Equal(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);

        var storedNotification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.EventId == verification.Request.Id);

        Assert.Equal(
            conflictingNotification.Id,
            storedNotification.Id);

        Assert.Equal(
            conflictingNotification.ConcurrencyStamp,
            storedNotification.ConcurrencyStamp);

        Assert.Null(
            confirmationDb.Database.CurrentTransaction);

        Assert.Empty(
            confirmationDb.ChangeTracker.Entries());

        // Remove the deliberately introduced conflict.
        var deleted = await fixture.Db
            .AccountSecurityNotifications
            .Where(item =>
                item.Id == conflictingNotification.Id &&
                item.UserId == user.Id)
            .ExecuteDeleteAsync();

        Assert.Equal(1, deleted);

        // The original verification must still be usable
        // because the failed transaction was rolled back.
        var retryResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.True(retryResult.Succeeded);

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.EmailChanged));


        var finalUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            finalUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            finalUser.UserName);

        Assert.NotEqual(
            originalSecurityStamp,
            finalUser.SecurityStamp);

        var finalRequest = await fixture.Db
            .PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        Assert.NotNull(finalRequest.ConsumedAt);

        var finalNotification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.EventId == verification.Request.Id);

        Assert.NotEqual(
            conflictingNotification.Id,
            finalNotification.Id);

        Assert.Equal(
            originalEmail,
            finalNotification.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            finalNotification.Status);
    }
}
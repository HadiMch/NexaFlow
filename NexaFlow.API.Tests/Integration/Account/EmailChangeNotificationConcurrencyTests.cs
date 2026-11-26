using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed partial class EmailChangeNotificationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentConfirmation_CreatesExactlyOneNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-concurrent-confirmation");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var firstScope =
            fixture.CreateIndependentScope();

        using var secondScope =
            fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var interceptor =
            fixture.EmailChangeConcurrency;

        var gate = interceptor.Arm(
            expectedArrivals: 2);

        var firstTask = firstService.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken),
            timeout.Token);

        var secondTask = secondService.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken),
            timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(
                timeout.Token);

            Assert.Equal(2, gate.Arrivals);

            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);

            // Neither confirmation has committed.
            Assert.False(
                await fixture.Db.AccountSecurityNotifications
                    .AnyAsync(
                        item =>
                            item.EventId == verification.Request.Id,
                        timeout.Token));
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(
                firstTask,
                secondTask);
        }

        var results = await Task.WhenAll(
            firstTask,
            secondTask);

        Assert.Single(
            results,
            result => result.Succeeded);

        var rejected = Assert.Single(
            results,
            result => !result.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus
                .ConcurrentModification,
            rejected.Status);

        var notifications = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id)
            .ToListAsync();

        var notification = Assert.Single(notifications);

        Assert.Equal(
            verification.Request.Id,
            notification.EventId);

        Assert.Equal(
            originalEmail,
            notification.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationType.EmailChanged,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(0, notification.AttemptCount);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.UserName);

        Assert.NotEqual(
            originalStamp,
            storedUser.SecurityStamp);

        var storedRequest = await fixture.Db
            .PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);

        Assert.Null(
            firstDb.Database.CurrentTransaction);

        Assert.Null(
            secondDb.Database.CurrentTransaction);

        var rejectedDb = results[0].Succeeded
            ? secondDb
            : firstDb;

        Assert.Empty(
            rejectedDb.ChangeTracker.Entries());
    }
}

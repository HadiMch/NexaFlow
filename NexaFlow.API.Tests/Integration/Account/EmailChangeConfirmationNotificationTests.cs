using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed partial class EmailChangeConfirmationNotificationTests
{
    [Fact]
    public async Task SuccessfulConfirmation_PersistsOriginalEmailNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-notification");

        var originalEmail = user.Email;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        var notification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id);

        Assert.Equal(
            verification.Request.Id,
            notification.EventId);

        Assert.Equal(
            originalEmail,
            notification.RecipientEmail);

        Assert.NotEqual(
            verification.Request.NewEmail,
            notification.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationType.EmailChanged,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(0, notification.AttemptCount);

        Assert.Equal(
            notification.CreatedAt,
            notification.NextAttemptAt);

        Assert.Null(notification.LastAttemptAt);
        Assert.Null(notification.DeliveredAt);
        Assert.Null(notification.FailedAt);
        Assert.Null(notification.LeaseId);
        Assert.Null(notification.LeaseExpiresAt);
    }

    [Fact]
    public async Task SuccessfulConfirmation_CommitsIdentityRequestAndNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-notification-atomic");

        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        using var independentScope =
            fixture.CreateIndependentScope();

        var independentDb =
            independentScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

        var storedUser = await independentDb.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        var storedRequest = await independentDb
            .PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        var notification = await independentDb
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.EventId == verification.Request.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.UserName);

        Assert.NotEqual(
            originalStamp,
            storedUser.SecurityStamp);

        Assert.NotNull(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);

        Assert.Equal(
            storedRequest.OriginalEmail,
            notification.RecipientEmail);

        Assert.Equal(
            storedRequest.UserId,
            notification.UserId);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Null(
            fixture.Db.Database.CurrentTransaction);
    }
}

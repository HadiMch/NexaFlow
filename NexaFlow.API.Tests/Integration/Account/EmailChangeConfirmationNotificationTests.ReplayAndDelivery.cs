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
    public async Task ReplayedConfirmation_DoesNotDuplicateNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-replay");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var confirmation = CreateConfirmation(
            verification.Request.Id,
            verification.EncodedToken);

        var firstResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.True(firstResult.Succeeded);

        var firstNotification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id);

        var secondResult = await service.ConfirmAsync(
            user.Id,
            confirmation);

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            secondResult.Status);

        var finalNotification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id);

        Assert.Equal(
            firstNotification.Id,
            finalNotification.Id);

        Assert.Equal(
            firstNotification.EventId,
            finalNotification.EventId);

        Assert.Equal(
            firstNotification.CreatedAt,
            finalNotification.CreatedAt);

        Assert.Equal(
            firstNotification.ConcurrencyStamp,
            finalNotification.ConcurrencyStamp);
    }

    [Fact]
    public async Task AnotherAccountCannotCreateNotificationForRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "notification-owner");

        var otherUser = await fixture.CreateUserAsync(
            "notification-other-user");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, owner);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            otherUser.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.EventId == verification.Request.Id ||
                    item.UserId == owner.Id ||
                    item.UserId == otherUser.Id));
    }

    [Fact]
    public async Task SuccessfulConfirmation_DoesNotSendEmailDirectly()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-no-direct-delivery");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var existingMessages =
            fixture.EmailSender.Messages.ToArray();

        Assert.NotEmpty(existingMessages);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.True(result.Succeeded);

        var finalMessages =
            fixture.EmailSender.Messages.ToArray();

        Assert.Equal(
            existingMessages.Length,
            finalMessages.Length);

        Assert.Equal(
            existingMessages,
            finalMessages);

        var notification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.EventId == verification.Request.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(0, notification.AttemptCount);

        Assert.Null(notification.DeliveredAt);
        Assert.Null(notification.LastAttemptAt);
    }
}

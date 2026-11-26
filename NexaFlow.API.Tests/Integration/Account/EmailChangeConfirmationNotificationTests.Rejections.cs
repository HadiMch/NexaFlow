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
    public async Task InvalidToken_DoesNotCreateNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-invalid-token");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                "invalid-token"));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.UserId == user.Id));

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == user.Id);

        Assert.Equal(
            originalEmail,
            storedUser.Email);

        Assert.Equal(
            originalStamp,
            storedUser.SecurityStamp);
    }

    [Fact]
    public async Task CancelledRequest_DoesNotCreateNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-cancelled-request");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var scope =
            fixture.CreateIndependentScope();

        var store = scope.ServiceProvider
            .GetRequiredService<
                PendingEmailChangeStore>();

        var cancelled = await store.CancelAsync(
            verification.Request.Id,
            user.Id);

        Assert.True(cancelled);

        var service = CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            result.Status);

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.UserId == user.Id));
    }
}

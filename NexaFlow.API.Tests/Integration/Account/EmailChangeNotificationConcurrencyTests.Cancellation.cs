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
    public async Task CancellationAfterValidation_DoesNotCreateNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "notification-concurrent-cancellation");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var confirmationScope =
            fixture.CreateIndependentScope();

        using var cancellationScope =
            fixture.CreateIndependentScope();

        var service =
            confirmationScope.ServiceProvider
                .GetRequiredService<
                    EmailChangeConfirmationService>();

        var requestStore =
            cancellationScope.ServiceProvider
                .GetRequiredService<
                    PendingEmailChangeStore>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var interceptor =
            fixture.EmailChangeConcurrency;

        var gate = interceptor.Arm(
            expectedArrivals: 1);

        var confirmationTask = service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken),
            timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(
                timeout.Token);

            Assert.Equal(1, gate.Arrivals);

            var cancelled = await requestStore.CancelAsync(
                verification.Request.Id,
                user.Id,
                timeout.Token);

            Assert.True(cancelled);
        }
        finally
        {
            interceptor.Disarm();

            await confirmationTask;
        }

        var result = await confirmationTask;

        Assert.Equal(
            EmailChangeConfirmationStatus
                .ConcurrentModification,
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

        var storedRequest = await fixture.Db
            .PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.CancelledAt);

        Assert.Null(storedRequest.ConsumedAt);
    }
}

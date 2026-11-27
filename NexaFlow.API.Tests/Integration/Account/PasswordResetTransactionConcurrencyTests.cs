using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentConfirmations_OnlyOnePasswordWins()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-concurrent");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        const string firstPassword =
            "FirstRecoveredPassword!2026";

        const string secondPassword =
            "SecondRecoveredPassword!2026";

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(2);

        var first = ConfirmAsync(
            fixture,
            CreateDto(request.Id, token, firstPassword),
            timeout.Token);

        var second = ConfirmAsync(
            fixture,
            CreateDto(request.Id, token, secondPassword),
            timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, gate.Arrivals);
            Assert.False(first.IsCompleted);
            Assert.False(second.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(first, second);
        }

        var results = await Task.WhenAll(first, second);

        Assert.Single(results, item => item.Succeeded);
        Assert.Single(results, item => !item.Succeeded);

        var rejected = results.Single(item => !item.Succeeded);

        Assert.Equal(
            PasswordResetConfirmationStatus.ConcurrentModification,
            rejected.Status);

        var winningPassword = results[0].Succeeded
            ? firstPassword
            : secondPassword;

        var losingPassword = results[0].Succeeded
            ? secondPassword
            : firstPassword;

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, winningPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, losingPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordReset,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(request.Id, notification.EventId);
        Assert.Equal(user.Email, notification.RecipientEmail);
        Assert.Equal(0, notification.AttemptCount);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

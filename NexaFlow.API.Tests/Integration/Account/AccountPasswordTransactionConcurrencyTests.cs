using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordTransactionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentChanges_OnlyOnePasswordAndEventWin()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-transaction-concurrent");

        var originalStamp = user.SecurityStamp;

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<AccountPasswordService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<AccountPasswordService>();

        var firstUser = await firstDb.Users.SingleAsync(
            item => item.Id == user.Id);

        var secondUser = await secondDb.Users.SingleAsync(
            item => item.Id == user.Id);

        const string firstPassword =
            "FirstConcurrentPassword!2026";

        const string secondPassword =
            "SecondConcurrentPassword!2026";

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordConcurrency;
        var gate = interceptor.Arm(2);

        var first = firstService.ChangePasswordAsync(
            firstUser,
            CreateRequest(newPassword: firstPassword),
            timeout.Token);

        var second = secondService.ChangePasswordAsync(
            secondUser,
            CreateRequest(newPassword: secondPassword),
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

        Assert.Single(results, result => result.Succeeded);

        var rejected = Assert.Single(
            results, result => !result.Succeeded);

        Assert.Contains(
            rejected.Errors,
            error => error.Code == "ConcurrencyFailure");

        var winningPassword = results[0].Succeeded
            ? firstPassword
            : secondPassword;

        var losingPassword = results[0].Succeeded
            ? secondPassword
            : firstPassword;

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, winningPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, losingPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordChanged,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(user.Email, notification.RecipientEmail);
        Assert.NotEqual(Guid.Empty, notification.EventId);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

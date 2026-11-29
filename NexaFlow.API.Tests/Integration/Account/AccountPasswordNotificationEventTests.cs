using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordNotificationEventTests
{
    [Fact]
    public async Task ConsecutivePasswordChanges_CreateDistinctEvents()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-distinct-events");

        var userId = user.Id;
        var service = CreateService(fixture);

        Assert.True((await service.ChangePasswordAsync(
            user, CreateRequest())).Succeeded);

        user = await fixture.ReloadUserAsync(userId);

        const string secondPassword =
            "NexaFlowSecondSecurePassword!2026";

        var second = await service.ChangePasswordAsync(
            user,
            CreateRequest(
                currentPassword: NewPassword,
                newPassword: secondPassword));

        Assert.True(second.Succeeded);

        Assert.Equal(2, await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .CountAsync(item =>
                item.UserId == userId &&
                item.Type == AccountSecurityEventType.PasswordChanged));

        var notifications = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .ToListAsync();

        Assert.Equal(2, notifications.Count);

        Assert.All(notifications, item =>
        {
            Assert.Equal(
                AccountSecurityNotificationType.PasswordChanged,
                item.Type);

            Assert.Equal(
                AccountSecurityNotificationStatus.Pending,
                item.Status);

            Assert.NotEqual(Guid.Empty, item.EventId);
        });

        Assert.Equal(
            2,
            notifications.Select(item => item.EventId)
                .Distinct()
                .Count());

        var account = await fixture.ReloadUserAsync(userId);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, secondPassword));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task StalePasswordChange_CannotCreateSecondEvent()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-stale-notification");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var staleService = scope.ServiceProvider
            .GetRequiredService<AccountPasswordService>();

        var staleAccount = await db.Users.SingleAsync(
            item => item.Id == user.Id);

        Assert.True((await CreateService(fixture)
            .ChangePasswordAsync(user, CreateRequest())).Succeeded);

        var rejected = await staleService.ChangePasswordAsync(
            staleAccount,
            CreateRequest());

        Assert.False(rejected.Succeeded);

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.PasswordChanged));

        Assert.Contains(
            rejected.Errors,
            error => error.Code == "ConcurrencyFailure");

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordChanged,
            notification.Type);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

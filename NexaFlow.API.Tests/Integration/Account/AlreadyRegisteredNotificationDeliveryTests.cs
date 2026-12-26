using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AlreadyRegisteredNotificationDeliveryTests
{
    [Theory]
    [InlineData("eligible", true)]
    [InlineData("inactive", false)]
    [InlineData("unconfirmed", false)]
    [InlineData("changed-email", false)]
    [InlineData("missing-account", false)]
    public async Task Delivery_RevalidatesCurrentAccount(
        string scenario,
        bool shouldDeliver)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var db = test.Fixture.Db;

        var user = await test.Fixture.CreateUserAsync(
            $"already-registered-{Guid.NewGuid():N}");

        try
        {
            await db.Users
                .Where(account => account.Id == user.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        account => account.IsActive,
                        scenario != "inactive")
                    .SetProperty(
                        account => account.EmailConfirmed,
                        scenario != "unconfirmed"));

            var recipient = scenario == "changed-email"
                ? $"previous-{Guid.NewGuid():N}@example.com"
                : user.Email!;

            var recipientUserId = scenario == "missing-account"
                ? item.UserId
                : user.Id;

            await db.AccountSecurityNotifications
                .Where(notification => notification.Id == item.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        notification => notification.Type,
                        AccountSecurityNotificationType.AlreadyRegistered)
                    .SetProperty(
                        notification => notification.UserId,
                        recipientUserId)
                    .SetProperty(
                        notification => notification.RecipientEmail,
                        recipient));

            db.ChangeTracker.Clear();

            var result = await CreateProcessor(test)
                .ProcessNextAsync();

            var stored = await test.ReloadAsync(item.Id);

            if (shouldDeliver)
            {
                Assert.Equal(
                    AccountSecurityNotificationProcessingResult.Delivered,
                    result);

                Assert.Equal(
                    AccountSecurityNotificationStatus.Delivered,
                    stored.Status);

                var message = Assert.Single(
                    test.Fixture.EmailSender.Messages);

                Assert.Equal(user.Email, message.ToAddress);
            }
            else
            {
                Assert.Equal(
                    AccountSecurityNotificationProcessingResult.InvalidMessage,
                    result);

                Assert.Equal(
                    AccountSecurityNotificationStatus.Failed,
                    stored.Status);

                Assert.NotNull(stored.FailedAt);
                Assert.Empty(test.Fixture.EmailSender.Messages);
            }

            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);
        }
        finally
        {
            db.ChangeTracker.Clear();

            await db.AccountSecurityNotifications
                .Where(notification => notification.Id == item.Id)
                .ExecuteDeleteAsync();
        }
    }
}
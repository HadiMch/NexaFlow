using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class WorkspaceOwnershipNotificationDeliveryTests
{
    [Theory]
    [InlineData("eligible", true)]
    [InlineData("cancelled", false)]
    [InlineData("inactive", false)]
    [InlineData("unconfirmed", false)]
    [InlineData("changed-email", false)]
    [InlineData("departed", false)]
    [InlineData("wrong-recipient", false)]
    public async Task Delivery_RevalidatesPendingTransfer(
        string scenario,
        bool shouldDeliver)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var db = test.Fixture.Db;

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(test.Fixture);

        await db.Users
            .Where(user => user.Id == recipient.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    user => user.EmailConfirmed, true));

        db.ChangeTracker.Clear();

        try
        {
            var issuance = await CreateService(
                db,
                TimeProvider.System)
                .IssueAsync(workspace.Id, owner.Id, recipient.Id);

            Assert.Equal(
                NexaFlow.API.Services.Workspaces
                    .WorkspaceOwnershipTransferIssuanceStatus.Created,
                issuance.Status);

            Assert.NotNull(issuance.TransferId);

            var notification = await db.AccountSecurityNotifications
                .AsNoTracking()
                .SingleAsync(item =>
                    item.EventId == issuance.TransferId.Value &&
                    item.Type ==
                        AccountSecurityNotificationType
                            .WorkspaceOwnershipRequested);

            Assert.Equal(recipient.Id, notification.UserId);
            Assert.Equal(recipient.Email, notification.RecipientEmail);

            var processingTime =
                AccountSecurityNotificationClaimTestHelper.Now;

            var transferId = issuance.TransferId.Value;

            var transfer = await db.WorkspaceOwnershipTransfers
                .AsNoTracking()
                .SingleAsync(item => item.Id == transferId);

            var lifetime = transfer.ExpiresAt - transfer.CreatedAt;
            var createdAt = processingTime.AddMinutes(-1);

            Assert.Equal(1,
                await db.WorkspaceOwnershipTransfers
                    .Where(item => item.Id == transferId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            item => item.CreatedAt, createdAt)
                        .SetProperty(
                            item => item.ExpiresAt, createdAt.Add(lifetime))));

            Assert.Equal(1,
                await db.AccountSecurityNotifications
                    .Where(item => item.Id == notification.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            item => item.CreatedAt, createdAt)
                        .SetProperty(
                            item => item.NextAttemptAt, processingTime)));

            db.ChangeTracker.Clear();

            switch (scenario)
            {
                case "cancelled":
                    await db.WorkspaceOwnershipTransfers
                        .Where(item => item.Id == issuance.TransferId)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                item => item.CancelledAt,
                                (DateTime?)DateTime.UtcNow));
                    break;

                case "inactive":
                    await db.Users
                        .Where(user => user.Id == recipient.Id)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                user => user.IsActive, false));
                    break;

                case "unconfirmed":
                    await db.Users
                        .Where(user => user.Id == recipient.Id)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                user => user.EmailConfirmed, false));
                    break;

                case "changed-email":
                    await db.AccountSecurityNotifications
                        .Where(item => item.Id == notification.Id)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                item => item.RecipientEmail,
                                "previous@example.com"));
                    break;

                case "departed":
                    var membership = new NexaFlow.API.Services
                        .Workspaces.WorkspaceMembershipService(
                            db, TimeProvider.System);

                    Assert.True(await membership.LeaveWorkspaceAsync(
                        workspace.Id,
                        recipient.Id,
                        CancellationToken.None));
                    break;

                case "wrong-recipient":
                    await db.AccountSecurityNotifications
                        .Where(item => item.Id == notification.Id)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                item => item.UserId, owner.Id));
                    break;
            }

            db.ChangeTracker.Clear();

            Assert.False(await db.AccountSecurityNotifications.AnyAsync(item =>
                item.Id != notification.Id &&
                item.Status == AccountSecurityNotificationStatus.Pending &&
                item.NextAttemptAt <= processingTime));

            var result = await CreateProcessor(test)
                .ProcessNextAsync();

            var stored = await test.ReloadAsync(notification.Id);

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

                Assert.Equal(recipient.Email, message.ToAddress);

                Assert.Equal(
                    "NexaFlow - Workspace ownership transfer request",
                    message.Subject);
            }
            else
            {
                Assert.Equal(
                    AccountSecurityNotificationProcessingResult.InvalidMessage,
                    result);

                Assert.Equal(
                    AccountSecurityNotificationStatus.Failed,
                    stored.Status);

                Assert.Empty(test.Fixture.EmailSender.Messages);
            }

            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);
        }
        finally
        {
            db.ChangeTracker.Clear();

            await db.AccountSecurityNotifications
                .Where(item =>
                    item.Type ==
                        AccountSecurityNotificationType
                            .WorkspaceOwnershipRequested &&
                    (item.UserId == recipient.Id ||
                     item.UserId == owner.Id))
                .ExecuteDeleteAsync();
        }
    }
}
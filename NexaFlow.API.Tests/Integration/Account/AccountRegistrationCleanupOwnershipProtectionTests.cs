using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupOwnershipProtectionTests
{
    [Theory]
    [InlineData("requester")]
    [InlineData("recipient")]
    [InlineData("audit-actor")]
    public async Task OwnershipReference_ProtectsAccount(
        string reference)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = "Synthetic ownership protection",
            CreatedAt = DateTime.UtcNow
        };

        var transfer = new WorkspaceOwnershipTransfer
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspace.Id,
            RequestedByUserId = reference == "requester"
                ? user.Id
                : Guid.NewGuid().ToString(),
            RecipientUserId = reference == "recipient"
                ? user.Id
                : Guid.NewGuid().ToString(),
            CreatedAt = DateTime.UtcNow,
            ConcurrencyStamp = Guid.NewGuid()
        };

        transfer.ExpiresAt =
            transfer.CreatedAt.AddHours(1);

        test.Db.Workspaces.Add(workspace);
        test.Db.WorkspaceOwnershipTransfers.Add(transfer);

        if (reference == "audit-actor")
        {
            test.Db.WorkspaceOwnershipTransferAuditEvents.Add(
                new WorkspaceOwnershipTransferAuditEvent
                {
                    Id = Guid.NewGuid(),
                    WorkspaceId = workspace.Id,
                    TransferId = transfer.Id,
                    ActorUserId = user.Id,
                    SessionId = null,
                    Type = (WorkspaceOwnershipTransferAuditType)5,
                    OccurredAt = transfer.CreatedAt
                });
        }

        try
        {
            await test.Db.SaveChangesAsync();
            test.Db.ChangeTracker.Clear();

            var now = user.CreatedAt.AddHours(
                test.Settings.UnverifiedAccountRetentionHours + 1);

            Assert.False(
                await test.CreateCleanup(now)
                    .DeleteEligibleAccountAsync(user.Id));

            Assert.True(await test.Db.Users
                .AnyAsync(item => item.Id == user.Id));

            Assert.True(await test.Db.WorkspaceOwnershipTransfers
                .AnyAsync(item => item.Id == transfer.Id));

            if (reference == "audit-actor")
            {
                Assert.True(await test.Db
                    .WorkspaceOwnershipTransferAuditEvents
                    .AnyAsync(item =>
                        item.TransferId == transfer.Id &&
                        item.ActorUserId == user.Id));
            }
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            await test.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteDeleteAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeServiceTests
{
    [Fact]
    public async Task EligibleWorkspace_IsPermanentlyPurged_AndAuditIsPreserved()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            workspace.Id,
            "administrator-test",
            "Approved permanent workspace removal",
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result.WorkspaceId);

        Assert.False(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(workspace.Name, audit.WorkspaceName);
        Assert.Equal("administrator-test", audit.PurgedByUserId);
        Assert.Equal(owner.Id, audit.DeletionRequestedByUserId);
        Assert.Equal(
            "Approved permanent workspace removal",
            audit.Reason);
    }

    [Fact]
    public async Task RecoveryPeriodNotExpired_PurgeIsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-early");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var now = DateTime.UtcNow;

        await fixture.Db.Workspaces
            .Where(item => item.Id == workspace.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.LifecycleStatus,
                    WorkspaceLifecycleStatus.PendingDeletion)
                .SetProperty(
                    item => item.DeletionRequestedAt,
                    (DateTime?)now.AddDays(-10))
                .SetProperty(
                    item => item.PurgeEligibleAt,
                    (DateTime?)now.AddDays(20))
                .SetProperty(
                    item => item.DeletionRequestedByUserId,
                    owner.Id));

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            workspace.Id,
            "administrator-test",
            "Premature purge attempt",
            CancellationToken.None);

        Assert.Null(result);

        Assert.True(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));

        Assert.Empty(await fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task EligibleWorkspace_PurgeDeletesAllDependentRecords_AndPreservesAudit()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-dependencies-owner");
        var recipient = await fixture.CreateUserAsync("purge-dependencies-recipient");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var now = DateTime.UtcNow;

        var customer = new Customer
        {
            WorkspaceId = workspace.Id,
            Name = "Purge Test Customer",
            Email = "purge-customer@example.com"
        };

        fixture.Db.Customers.Add(customer);

        var product = new Product
        {
            WorkspaceId = workspace.Id,
            Name = "Purge Test Product",
            SKU = $"PURGE-{Guid.NewGuid():N}",
            Quantity = 5,
            Price = 25m
        };

        var task = new BusinessTask
        {
            WorkspaceId = workspace.Id,
            Title = "Purge Test Task",
            Priority = "Medium",
            Status = "To Do"
        };

        var invitation = new WorkspaceInvitation
        {
            WorkspaceId = workspace.Id,
            InvitedByUserId = owner.Id,
            RecipientEmail = recipient.Email!,
            NormalizedRecipientEmail = recipient.NormalizedEmail!,
            TokenHash = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };

        var transfer = new WorkspaceOwnershipTransfer
        {
            WorkspaceId = workspace.Id,
            RequestedByUserId = owner.Id,
            RecipientUserId = recipient.Id,
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };

        fixture.Db.Products.Add(product);
        fixture.Db.BusinessTasks.Add(task);
        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);

        await fixture.Db.SaveChangesAsync();

        var activity = new CustomerActivity
        {
            CustomerId = customer.Id,
            Type = "Note",
            Description = "Purge dependency verification",
            CreatedAt = now
        };

        var delivery = new WorkspaceInvitationDelivery
        {
            InvitationId = invitation.Id,
            ProtectedToken = "protected-test-token",
            Status = WorkspaceInvitationDeliveryStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now
        };

        var ownershipAudit = new WorkspaceOwnershipTransferAuditEvent
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspace.Id,
            TransferId = transfer.Id,
            ActorUserId = owner.Id,
            SessionId = Guid.NewGuid(),
            Type = (WorkspaceOwnershipTransferAuditType)1,
            OccurredAt = now
        };

        fixture.Db.CustomerActivities.Add(activity);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);
        fixture.Db.WorkspaceOwnershipTransferAuditEvents.Add(ownershipAudit);

        await fixture.Db.SaveChangesAsync();

        Assert.True(await fixture.Db.Customers.AnyAsync(x => x.Id == customer.Id));
        Assert.True(await fixture.Db.CustomerActivities.AnyAsync(x => x.Id == activity.Id));
        Assert.True(await fixture.Db.Products.AnyAsync(x => x.Id == product.Id));
        Assert.True(await fixture.Db.BusinessTasks.AnyAsync(x => x.Id == task.Id));
        Assert.True(await fixture.Db.WorkspaceInvitations.AnyAsync(x => x.Id == invitation.Id));
        Assert.True(await fixture.Db.WorkspaceInvitationDeliveries.AnyAsync(x => x.Id == delivery.Id));
        Assert.True(await fixture.Db.WorkspaceOwnershipTransfers.AnyAsync(x => x.Id == transfer.Id));
        Assert.True(await fixture.Db.WorkspaceOwnershipTransferAuditEvents.AnyAsync(x => x.Id == ownershipAudit.Id));
        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(x => x.WorkspaceId == workspace.Id));
        var customerId = customer.Id;
        var productId = product.Id;
        var taskId = task.Id;
        var invitationId = invitation.Id;
        var transferId = transfer.Id;
        var activityId = activity.Id;
        var deliveryId = delivery.Id;
        var ownershipAuditId = ownershipAudit.Id;

        await MarkPurgeEligibleAsync(
            fixture,
            workspace.Id,
            owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db,
            TimeProvider.System);

        var result = await service.PurgeAsync(
            workspace.Id,
            "administrator-test",
            "Complete dependent-record cleanup verification",
            CancellationToken.None);

        Assert.NotNull(result);

        Assert.False(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db.Customers
            .AnyAsync(item => item.Id == customerId));

        Assert.False(await fixture.Db.CustomerActivities
            .AnyAsync(item => item.Id == activityId));

        Assert.False(await fixture.Db.Products
            .AnyAsync(item => item.Id == productId));

        Assert.False(await fixture.Db.BusinessTasks
            .AnyAsync(item => item.Id == taskId));

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item => item.Id == invitationId));

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item => item.Id == deliveryId));

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.Id == transferId));

        Assert.False(await fixture.Db.WorkspaceOwnershipTransferAuditEvents
            .AnyAsync(item => item.Id == ownershipAuditId));

        var purgeAudit = await fixture.Db.WorkspacePurgeAuditEvents
            .AsNoTracking()
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(owner.Id, purgeAudit.DeletionRequestedByUserId);
        Assert.Equal("administrator-test", purgeAudit.PurgedByUserId);
        Assert.Equal(
            "Complete dependent-record cleanup verification",
            purgeAudit.Reason);
    }
}
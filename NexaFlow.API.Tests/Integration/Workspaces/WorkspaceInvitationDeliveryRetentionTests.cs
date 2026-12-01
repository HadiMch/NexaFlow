using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryRetentionTests
{
    [Theory]
    [InlineData("delivered", true)]
    [InlineData("failed", true)]
    [InlineData("cancelled", true)]
    [InlineData("delivered", false)]
    [InlineData("failed", false)]
    [InlineData("cancelled", false)]
    [InlineData("pending", true)]
    [InlineData("processing", true)]
    public async Task Retention_DeletesOnlyOldTerminalDeliveries(
        string scenario, bool old)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-retention");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var timestamp = old
            ? helper.Now.AddDays(-31)
            : helper.Now.AddDays(-29);

        delivery.CreatedAt = timestamp.AddDays(-1);
        delivery.NextAttemptAt = delivery.CreatedAt;

        switch (scenario)
        {
            case "delivered":
                delivery.Status =
                    WorkspaceInvitationDeliveryStatus.Delivered;

                delivery.AttemptCount = 1;
                delivery.LastAttemptAt = timestamp;
                delivery.DeliveredAt = timestamp;
                delivery.ProtectedToken = null;
                break;

            case "failed":
                delivery.Status =
                    WorkspaceInvitationDeliveryStatus.Failed;

                delivery.AttemptCount = 1;
                delivery.LastAttemptAt = timestamp;
                delivery.FailedAt = timestamp;
                delivery.ProtectedToken = null;
                break;

            case "cancelled":
                delivery.Status =
                    WorkspaceInvitationDeliveryStatus.Cancelled;

                delivery.CancelledAt = timestamp;
                delivery.ProtectedToken = null;
                break;

            case "processing":
                delivery.Status =
                    WorkspaceInvitationDeliveryStatus.Processing;

                delivery.AttemptCount = 1;
                delivery.LastAttemptAt = timestamp;
                delivery.LeaseId = Guid.NewGuid();
                delivery.LeaseExpiresAt = timestamp.AddMinutes(3);
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service =
            new WorkspaceInvitationDeliveryRetentionService(
                fixture.Db,
                Microsoft.Extensions.Options.Options.Create(
                    new WorkspaceInvitationDeliveryOptions()),
                helper.Clock);

        var shouldDelete = old &&
            scenario is "delivered" or "failed" or "cancelled";

        Assert.Equal(
            shouldDelete ? 1 : 0,
            await service.DeleteExpiredAsync());

        Assert.Equal(!shouldDelete,
            await fixture.Db.WorkspaceInvitationDeliveries
                .AnyAsync(item => item.Id == delivery.Id));

        Assert.True(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item => item.Id == delivery.InvitationId));

        Assert.Equal(0, await service.DeleteExpiredAsync());
    }
}

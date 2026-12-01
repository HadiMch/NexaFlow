using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryTerminalTests
{
    [Theory]
    [InlineData(WorkspaceInvitationDeliveryStatus.Delivered)]
    [InlineData(WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData(WorkspaceInvitationDeliveryStatus.Cancelled)]
    public async Task TerminalDelivery_CanBePersistedWithoutToken(
        WorkspaceInvitationDeliveryStatus status)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-terminal");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        MarkProcessing(delivery);

        delivery.Status = status;
        delivery.ProtectedToken = null;
        delivery.LeaseId = null;
        delivery.LeaseExpiresAt = null;

        var terminalTime = delivery.CreatedAt.AddSeconds(10);

        switch (status)
        {
            case WorkspaceInvitationDeliveryStatus.Delivered:
                delivery.DeliveredAt = terminalTime;
                break;

            case WorkspaceInvitationDeliveryStatus.Failed:
                delivery.FailedAt = terminalTime;
                break;

            case WorkspaceInvitationDeliveryStatus.Cancelled:
                delivery.CancelledAt = terminalTime;
                break;
        }

        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(status, stored.Status);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }
}

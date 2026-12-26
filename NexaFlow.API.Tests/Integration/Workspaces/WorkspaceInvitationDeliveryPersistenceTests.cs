using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryPersistenceTests
{
    [Fact]
    public async Task PendingDelivery_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(invitation.Id, stored.InvitationId);
        Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
        Assert.NotNull(stored.ProtectedToken);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.LastAttemptAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task ProcessingDelivery_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-processing");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        MarkProcessing(delivery);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.LastAttemptAt);
        Assert.Equal(delivery.LeaseId, stored.LeaseId);
        Assert.NotNull(stored.LeaseExpiresAt);
        Assert.NotNull(stored.ProtectedToken);
    }

    [Fact]
    public async Task RemovingInvitation_RemovesDelivery()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-cascade");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.WorkspaceInvitations
            .Where(item => item.Id == invitation.Id)
            .ExecuteDeleteAsync();

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item => item.Id == delivery.Id));
    }
}

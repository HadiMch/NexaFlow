using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryTerminalConstraintTests
{
    [Theory]
    [InlineData(WorkspaceInvitationDeliveryStatus.Delivered)]
    [InlineData(WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData(WorkspaceInvitationDeliveryStatus.Cancelled)]
    public async Task TerminalDelivery_CannotRetainEncryptedToken(
        WorkspaceInvitationDeliveryStatus status)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-token-retention");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        MarkProcessing(delivery);

        delivery.Status = status;
        delivery.LeaseId = null;
        delivery.LeaseExpiresAt = null;

        var now = delivery.CreatedAt.AddSeconds(10);

        switch (status)
        {
            case WorkspaceInvitationDeliveryStatus.Delivered:
                delivery.DeliveredAt = now;
                break;

            case WorkspaceInvitationDeliveryStatus.Failed:
                delivery.FailedAt = now;
                break;

            case WorkspaceInvitationDeliveryStatus.Cancelled:
                delivery.CancelledAt = now;
                break;
        }

        fixture.Db.WorkspaceInvitations.Add(invitation);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            "CK_WorkspaceInvitationDeliveries_ProtectedToken",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();
    }

    [Theory]
    [InlineData(WorkspaceInvitationDeliveryStatus.Delivered, "DeliveredAt")]
    [InlineData(WorkspaceInvitationDeliveryStatus.Failed, "FailedAt")]
    [InlineData(WorkspaceInvitationDeliveryStatus.Cancelled, "CancelledAt")]
    public async Task TerminalDelivery_RequiresTerminalTimestamp(
        WorkspaceInvitationDeliveryStatus status,
        string constraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-timestamp");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        MarkProcessing(delivery);

        delivery.Status = status;
        delivery.ProtectedToken = null;
        delivery.LeaseId = null;
        delivery.LeaseExpiresAt = null;

        fixture.Db.WorkspaceInvitations.Add(invitation);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            $"CK_WorkspaceInvitationDeliveries_{constraint}",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();
    }
}

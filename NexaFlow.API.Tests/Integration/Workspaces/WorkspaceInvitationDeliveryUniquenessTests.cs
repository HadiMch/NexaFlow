using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryUniquenessTests
{
    [Fact]
    public async Task Invitation_CannotHaveDuplicateDeliveries()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-duplicate");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var first = CreateDelivery(invitation);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        fixture.Db.WorkspaceInvitationDeliveries.Add(first);

        await fixture.Db.SaveChangesAsync();

        var second = new NexaFlow.API.Models.WorkspaceInvitationDelivery
        {
            InvitationId = invitation.Id,
            ProtectedToken = first.ProtectedToken,
            CreatedAt = first.CreatedAt,
            NextAttemptAt = first.NextAttemptAt
        };

        fixture.Db.WorkspaceInvitationDeliveries.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_WorkspaceInvitationDeliveries_InvitationId",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(1, await fixture.Db.WorkspaceInvitationDeliveries
            .CountAsync(item => item.InvitationId == invitation.Id));
    }

    [Fact]
    public async Task Delivery_RequiresExistingInvitation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-orphan");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgres.SqlState);

        fixture.Db.ChangeTracker.Clear();
    }
}

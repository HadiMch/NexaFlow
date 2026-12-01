using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryClaimTests
{
    [Fact]
    public async Task DueDelivery_CanBeClaimed()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("claim-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        await fixture.Db.SaveChangesAsync();

        var claim = await helper.CreateClaims(fixture.Db)
            .ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(delivery.Id, claim.DeliveryId);
        Assert.Equal(delivery.InvitationId, claim.InvitationId);
        Assert.NotEqual(Guid.Empty, claim.LeaseId);
        Assert.Equal(1, claim.AttemptCount);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(claim.LeaseId, stored.LeaseId);
        Assert.Equal(helper.Now, stored.LastAttemptAt);
        Assert.Equal(helper.Now.AddSeconds(180), stored.LeaseExpiresAt);
        Assert.Equal(claim.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
        Assert.NotEqual(delivery.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ProcessingDelivery_CannotBeClaimedAgain()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("claim-once");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        await fixture.Db.SaveChangesAsync();

        var claims = helper.CreateClaims(fixture.Db);

        var first = await claims.ClaimNextAsync();
        var second = await claims.ClaimNextAsync();

        Assert.NotNull(first);
        Assert.Equal(delivery.Id, first.DeliveryId);
        Assert.Null(second);
    }

    [Fact]
    public async Task EarlierDueDelivery_IsClaimedFirst()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("claim-order");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var later = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        later.NextAttemptAt = helper.Now.AddMinutes(-1);

        var earlier = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        earlier.NextAttemptAt = helper.Now.AddMinutes(-2);

        await fixture.Db.SaveChangesAsync();

        var claims = helper.CreateClaims(fixture.Db);

        var first = await claims.ClaimNextAsync();
        var second = await claims.ClaimNextAsync();

        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.Equal(earlier.Id, first.DeliveryId);
        Assert.Equal(later.Id, second.DeliveryId);
    }
}

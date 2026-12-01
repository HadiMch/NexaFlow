using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryCompletionTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("wrong-lease", false)]
    [InlineData("wrong-delivery", false)]
    [InlineData("empty-lease", false)]
    [InlineData("empty-delivery", false)]
    public async Task Completion_RequiresOwnedLease(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "delivery-completion");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper =
            new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        await fixture.Db.SaveChangesAsync();

        var claim = await helper.CreateClaims(fixture.Db)
            .ClaimNextAsync();

        Assert.NotNull(claim);

        fixture.Db.ChangeTracker.Clear();

        var before = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        var completion =
            new WorkspaceInvitationDeliveryCompletionService(
                helper.CreateLeases(fixture.Db),
                helper.Clock);

        var deliveryId = scenario switch
        {
            "wrong-delivery" => Guid.NewGuid(),
            "empty-delivery" => Guid.Empty,
            _ => claim.DeliveryId
        };

        var leaseId = scenario switch
        {
            "wrong-lease" => Guid.NewGuid(),
            "empty-lease" => Guid.Empty,
            _ => claim.LeaseId
        };

        Assert.Equal(expected,
            await completion.CompleteAsync(deliveryId, leaseId));

        var after = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        if (expected)
        {
            Assert.Equal(
                WorkspaceInvitationDeliveryStatus.Delivered,
                after.Status);

            Assert.Equal(helper.Now, after.DeliveredAt);

            Assert.Null(after.ProtectedToken);
            Assert.Null(after.LeaseId);
            Assert.Null(after.LeaseExpiresAt);

            Assert.NotEqual(
                before.ConcurrencyStamp,
                after.ConcurrencyStamp);

            Assert.False(await completion.CompleteAsync(
                claim.DeliveryId, claim.LeaseId));
        }
        else
        {
            Assert.Equal(before.Status, after.Status);
            Assert.Equal(before.ProtectedToken, after.ProtectedToken);
            Assert.Equal(before.LeaseId, after.LeaseId);
            Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
        }

        Assert.Equal(before.AttemptCount, after.AttemptCount);
    }
}

using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryLeaseTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("wrong-lease", false)]
    [InlineData("wrong-delivery", false)]
    [InlineData("empty-lease", false)]
    [InlineData("empty-delivery", false)]
    [InlineData("expired", false)]
    [InlineData("boundary", false)]
    [InlineData("pending", false)]
    public async Task LeaseOwnership_IsStrictlyValidated(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lease-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        if (scenario != "pending")
        {
            MarkProcessing(delivery);

            delivery.LastAttemptAt = helper.Now.AddMinutes(-1);
            delivery.LeaseExpiresAt = helper.Now.AddMinutes(2);
        }

        if (scenario == "expired")
        {
            delivery.LeaseExpiresAt = helper.Now.AddSeconds(-1);
        }

        if (scenario == "boundary")
        {
            delivery.LeaseExpiresAt = helper.Now;
        }

        await fixture.Db.SaveChangesAsync();

        var deliveryId = scenario switch
        {
            "wrong-delivery" => Guid.NewGuid(),
            "empty-delivery" => Guid.Empty,
            _ => delivery.Id
        };

        var leaseId = scenario switch
        {
            "wrong-lease" => Guid.NewGuid(),
            "empty-lease" => Guid.Empty,
            _ => delivery.LeaseId ?? Guid.NewGuid()
        };

        var result = await helper.CreateLeases(fixture.Db)
            .IsOwnedAsync(deliveryId, leaseId);

        Assert.Equal(expected, result);
    }
}

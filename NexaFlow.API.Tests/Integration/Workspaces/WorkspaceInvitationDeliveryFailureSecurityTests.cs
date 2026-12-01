using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryFailureSecurityTests
{
    [Theory]
    [InlineData("wrong-lease")]
    [InlineData("wrong-delivery")]
    [InlineData("empty-lease")]
    [InlineData("expired")]
    [InlineData("boundary")]
    [InlineData("pending")]
    public async Task InvalidLease_CannotModifyDelivery(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("failure-security");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        if (scenario != "pending")
        {
            MarkProcessing(delivery);

            delivery.LastAttemptAt = helper.Now.AddMinutes(-2);
            delivery.LeaseExpiresAt = helper.Now.AddMinutes(1);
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
        fixture.Db.ChangeTracker.Clear();

        var before = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions());

        var service =
            new WorkspaceInvitationDeliveryFailureService(
                helper.CreateLeases(fixture.Db),
                new WorkspaceInvitationRetryDelayCalculator(options),
                options,
                helper.Clock);

        var deliveryId = scenario == "wrong-delivery"
            ? Guid.NewGuid()
            : delivery.Id;

        var leaseId = scenario switch
        {
            "wrong-lease" => Guid.NewGuid(),
            "empty-lease" => Guid.Empty,
            _ => delivery.LeaseId ?? Guid.NewGuid()
        };

        Assert.False(await service.FailAsync(
            deliveryId, leaseId, permanent: true));

        var after = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.ProtectedToken, after.ProtectedToken);
        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
        Assert.Equal(before.AttemptCount, after.AttemptCount);
        Assert.Equal(before.LeaseId, after.LeaseId);
        Assert.Equal(before.LeaseExpiresAt, after.LeaseExpiresAt);
        Assert.Equal(before.NextAttemptAt, after.NextAttemptAt);
    }
}

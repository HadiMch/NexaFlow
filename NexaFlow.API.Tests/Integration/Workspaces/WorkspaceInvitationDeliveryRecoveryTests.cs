using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryRecoveryTests
{
    [Theory]
    [InlineData("retry", WorkspaceInvitationDeliveryStatus.Pending)]
    [InlineData("exhausted", WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData("revoked", WorkspaceInvitationDeliveryStatus.Cancelled)]
    [InlineData("expired", WorkspaceInvitationDeliveryStatus.Cancelled)]
    [InlineData("active", WorkspaceInvitationDeliveryStatus.Processing)]
    [InlineData("boundary", WorkspaceInvitationDeliveryStatus.Pending)]
    public async Task Recovery_HandlesLeaseLifecycle(
        string scenario,
        WorkspaceInvitationDeliveryStatus expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-recovery");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        MarkProcessing(delivery);

        delivery.LastAttemptAt = helper.Now.AddMinutes(-3);
        delivery.LeaseExpiresAt = helper.Now.AddSeconds(-1);

        switch (scenario)
        {
            case "exhausted":
                delivery.AttemptCount = 5;
                break;

            case "revoked":
                invitation.RevokedAt = helper.Now;
                break;

            case "expired":
                invitation.ExpiresAt = helper.Now.AddSeconds(-1);
                break;

            case "active":
                delivery.LeaseExpiresAt = helper.Now.AddMinutes(1);
                break;

            case "boundary":
                delivery.LeaseExpiresAt = helper.Now;
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions());

        var recovery =
            new WorkspaceInvitationDeliveryRecoveryService(
                fixture.Db,
                new WorkspaceInvitationRetryDelayCalculator(options),
                options,
                helper.Clock);

        Assert.Equal(
            scenario == "active" ? 0 : 1,
            await recovery.RecoverAsync());

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(expected, stored.Status);
        Assert.Equal(delivery.AttemptCount, stored.AttemptCount);

        if (scenario == "active")
        {
            Assert.Equal(delivery.LeaseId, stored.LeaseId);
            Assert.Equal(
                delivery.ConcurrencyStamp,
                stored.ConcurrencyStamp);
        }
        else
        {
            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);

            Assert.NotEqual(
                delivery.ConcurrencyStamp,
                stored.ConcurrencyStamp);

            if (expected == WorkspaceInvitationDeliveryStatus.Pending)
            {
                Assert.Equal(
                    helper.Now.AddSeconds(30),
                    stored.NextAttemptAt);

                Assert.Equal(
                    delivery.ProtectedToken,
                    stored.ProtectedToken);
            }
            else
            {
                Assert.Null(stored.ProtectedToken);
            }
        }

        Assert.Equal(0, await recovery.RecoverAsync());
    }
}

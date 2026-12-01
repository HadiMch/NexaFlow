using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryReconciliationTests
{
    [Theory]
    [InlineData("expired", false)]
    [InlineData("expired", true)]
    [InlineData("revoked", false)]
    [InlineData("revoked", true)]
    [InlineData("accepted", false)]
    [InlineData("declined", false)]
    [InlineData("exhausted", false)]
    [InlineData("valid", false)]
    [InlineData("valid", true)]
    public async Task Reconciliation_HandlesInvalidDeliveries(
        string scenario, bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-reconcile");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        if (processing)
        {
            MarkProcessing(delivery);

            delivery.LastAttemptAt = helper.Now.AddMinutes(-1);
            delivery.LeaseExpiresAt = helper.Now.AddMinutes(2);
        }

        switch (scenario)
        {
            case "expired":
                invitation.ExpiresAt = helper.Now.AddSeconds(-1);
                break;

            case "revoked":
                invitation.RevokedAt = helper.Now;
                break;

            case "accepted":
                invitation.AcceptedAt = helper.Now;
                invitation.AcceptedByUserId = owner.Id;
                break;

            case "declined":
                invitation.DeclinedAt = helper.Now;
                break;

            case "exhausted":
                delivery.AttemptCount = 5;
                delivery.LastAttemptAt = helper.Now.AddMinutes(-1);
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service =
            new WorkspaceInvitationDeliveryReconciliationService(
                fixture.Db,
                Microsoft.Extensions.Options.Options.Create(
                    new WorkspaceInvitationDeliveryOptions()),
                helper.Clock);

        Assert.Equal(
            scenario == "valid" ? 0 : 1,
            await service.ReconcileAsync());

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        if (scenario == "valid")
        {
            Assert.Equal(delivery.Status, stored.Status);
            Assert.Equal(
                delivery.ProtectedToken,
                stored.ProtectedToken);

            Assert.Equal(
                delivery.ConcurrencyStamp,
                stored.ConcurrencyStamp);
        }
        else
        {
            Assert.Equal(
                scenario == "exhausted"
                    ? WorkspaceInvitationDeliveryStatus.Failed
                    : WorkspaceInvitationDeliveryStatus.Cancelled,
                stored.Status);

            Assert.Null(stored.ProtectedToken);
            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);

            Assert.NotEqual(
                delivery.ConcurrencyStamp,
                stored.ConcurrencyStamp);
        }

        Assert.Equal(0, await service.ReconcileAsync());
    }
}

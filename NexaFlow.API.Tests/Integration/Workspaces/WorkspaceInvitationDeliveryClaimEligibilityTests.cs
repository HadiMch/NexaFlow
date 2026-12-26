using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryClaimEligibilityTests
{
    [Theory]
    [InlineData("future")]
    [InlineData("expired")]
    [InlineData("revoked")]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("attempt-limit")]
    [InlineData("processing")]
    [InlineData("pending-workspace")]
    public async Task IneligibleDelivery_IsNotClaimed(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("claim-ineligible");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        switch (scenario)
        {
            case "future":
                delivery.NextAttemptAt = helper.Now.AddMinutes(1);
                break;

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

            case "attempt-limit":
                delivery.AttemptCount = 5;
                delivery.LastAttemptAt = helper.Now.AddMinutes(-1);
                break;

            case "processing":
                MarkProcessing(delivery);
                break;
        }

        await fixture.Db.SaveChangesAsync();
        await fixture.Db.Entry(delivery).ReloadAsync();

        if (scenario == "pending-workspace")
        {
            await WorkspaceLifecycleTestHelper.MarkPendingAsync(
                fixture, workspace.Id, owner.Id);
        }


        var originalStamp = delivery.ConcurrencyStamp;
        var originalAttempts = delivery.AttemptCount;

        var claim = await helper.CreateClaims(fixture.Db)
            .ClaimNextAsync();

        Assert.Null(claim);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(originalStamp, stored.ConcurrencyStamp);
        Assert.Equal(originalAttempts, stored.AttemptCount);
        Assert.Equal(delivery.Status, stored.Status);
    }
}

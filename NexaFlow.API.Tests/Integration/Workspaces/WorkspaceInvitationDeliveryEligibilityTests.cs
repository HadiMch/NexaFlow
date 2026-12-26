using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryEligibilityTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("inactive-owner", false)]
    [InlineData("pending-workspace", false)]
    [InlineData("demoted-owner", false)]
    [InlineData("removed-owner", false)]
    [InlineData("expired", false)]
    [InlineData("revoked", false)]
    [InlineData("accepted", false)]
    [InlineData("declined", false)]
    [InlineData("expired-lease", false)]
    [InlineData("wrong-lease", false)]
    [InlineData("pending", false)]
    public async Task DeliveryEligibility_RejectsUnsafeDelivery(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "delivery-eligibility");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        if (scenario != "pending")
        {
            MarkProcessing(delivery);

            delivery.LastAttemptAt = helper.Now.AddMinutes(-1);
            delivery.LeaseExpiresAt = helper.Now.AddMinutes(2);
        }

        switch (scenario)
        {
            case "expired":
                invitation.ExpiresAt = helper.Now;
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

            case "expired-lease":
                delivery.LeaseExpiresAt = helper.Now;
                break;
        }

        await fixture.Db.SaveChangesAsync();

        if (scenario == "pending-workspace")
        {
            await WorkspaceLifecycleTestHelper.MarkPendingAsync(
                fixture, workspace.Id, owner.Id);
        }


        if (scenario == "inactive-owner")
        {
            await fixture.Db.Users
                .Where(user => user.Id == owner.Id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        user => user.IsActive, false));
        }

        if (scenario == "demoted-owner")
        {
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.UserId == owner.Id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        member => member.Role, WorkspaceRole.Admin));
        }

        if (scenario == "removed-owner")
        {
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.UserId == owner.Id)
                .ExecuteDeleteAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        var service =
            new WorkspaceInvitationDeliveryEligibilityService(
                fixture.Db,
                helper.CreateLeases(fixture.Db),
                helper.Clock);

        var leaseId = scenario == "wrong-lease"
            ? Guid.NewGuid()
            : delivery.LeaseId ?? Guid.NewGuid();

        Assert.Equal(expected,
            await service.IsEligibleAsync(delivery.Id, leaseId));
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryProcessorFailureTests
{
    [Theory]
    [InlineData("smtp-failure", WorkspaceInvitationDeliveryProcessingResult.DeliveryFailed, false)]
    [InlineData("smtp-timeout", WorkspaceInvitationDeliveryProcessingResult.DeliveryFailed, false)]
    [InlineData("final-attempt", WorkspaceInvitationDeliveryProcessingResult.DeliveryFailed, true)]
    [InlineData("invalid-token", WorkspaceInvitationDeliveryProcessingResult.InvalidProtectedToken, true)]
    [InlineData("wrong-hash", WorkspaceInvitationDeliveryProcessingResult.InvalidProtectedToken, true)]
    [InlineData("invalid-recipient", WorkspaceInvitationDeliveryProcessingResult.InvalidMessage, true)]
    [InlineData("inactive-owner", WorkspaceInvitationDeliveryProcessingResult.InvitationIneligible, true)]
    [InlineData("demoted-owner", WorkspaceInvitationDeliveryProcessingResult.InvitationIneligible, true)]
    public async Task UnsafeOrFailedDelivery_IsHandled(
        string scenario,
        WorkspaceInvitationDeliveryProcessingResult expected,
        bool terminal)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-failure");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        helper.AssignToken(fixture, delivery);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        switch (scenario)
        {
            case "smtp-failure":
            case "final-attempt":
                fixture.EmailSender.FailDelivery = true;
                break;

            case "smtp-timeout":
                fixture.EmailSender.CancelDelivery = true;
                break;

            case "invalid-token":
                delivery.ProtectedToken = "invalid-protected-token";
                break;

            case "wrong-hash":
                invitation.TokenHash = helper.Security.Tokens.HashToken(
                    helper.Security.Tokens.GenerateToken());
                break;

            case "invalid-recipient":
                invitation.RecipientEmail = "invalid-recipient";
                break;
        }

        await fixture.Db.SaveChangesAsync();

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

        fixture.Db.ChangeTracker.Clear();

        var processor = CreateProcessor(
            fixture,
            helper,
            maxAttempts: scenario == "final-attempt" ? 1 : 5);

        Assert.Equal(expected, await processor.ProcessNextAsync());

        Assert.Empty(fixture.EmailSender.Messages);

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            terminal
                ? WorkspaceInvitationDeliveryStatus.Failed
                : WorkspaceInvitationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);

        if (terminal)
        {
            Assert.Null(stored.ProtectedToken);
            Assert.Equal(helper.Queue.Now, stored.FailedAt);
        }
        else
        {
            Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
            Assert.Null(stored.FailedAt);

            Assert.Equal(
                helper.Queue.Now.AddSeconds(30),
                stored.NextAttemptAt);
        }
    }
}

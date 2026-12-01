using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryProcessorTests
{
    [Fact]
    public async Task DueInvitation_IsDeliveredAndTokenRemoved()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-success");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var token = helper.AssignToken(fixture, delivery);

        await fixture.Db.SaveChangesAsync();

        var processor = CreateProcessor(fixture, helper);

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.Delivered,
            await processor.ProcessNextAsync());

        var message = Assert.Single(fixture.EmailSender.Messages);

        Assert.Equal(
            "NexaFlow - Workspace invitation",
            message.Subject);

        Assert.Contains(token, message.TextBody);
        Assert.Contains(token, message.HtmlBody!);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Equal(helper.Queue.Now, stored.DeliveredAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.NoDelivery,
            await processor.ProcessNextAsync());

        Assert.Single(fixture.EmailSender.Messages);

        Assert.Equal(1, await fixture.Db.WorkspaceMemberships
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task EmptyQueue_DoesNotSendEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.NoDelivery,
            await CreateProcessor(fixture, helper).ProcessNextAsync());

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task FutureDelivery_IsNotProcessed()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-future");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        helper.AssignToken(fixture, delivery);

        delivery.NextAttemptAt = helper.Queue.Now.AddMinutes(1);

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.NoDelivery,
            await CreateProcessor(fixture, helper).ProcessNextAsync());

        Assert.Empty(fixture.EmailSender.Messages);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Equal(delivery.ConcurrencyStamp, stored.ConcurrencyStamp);
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryProcessorFinalizationTests
{
    [Fact]
    public async Task SuccessfulSend_IsFinalizedDespiteShutdown()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-finalize");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        helper.AssignToken(fixture, delivery);

        await fixture.Db.SaveChangesAsync();

        using var cancellation = new CancellationTokenSource();

        var sender = new SuccessfulSender(cancellation);

        var processor = CreateProcessor(fixture, helper, sender);

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.Delivered,
            await processor.ProcessNextAsync(cancellation.Token));

        Assert.True(cancellation.IsCancellationRequested);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.NotNull(stored.DeliveredAt);
        Assert.Equal(1, stored.AttemptCount);
    }

    private sealed class SuccessfulSender(
        CancellationTokenSource cancellation) : IEmailSender
    {
        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            cancellation.Cancel();

            return Task.CompletedTask;
        }
    }
}

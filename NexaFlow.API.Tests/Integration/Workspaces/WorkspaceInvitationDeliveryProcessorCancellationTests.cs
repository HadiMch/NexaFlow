using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryProcessorCancellationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_PreservesRecoverableDelivery(
        bool cancelBeforeClaim)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-cancel");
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

        var sender = new CancellingSender(cancellation);

        if (cancelBeforeClaim)
        {
            cancellation.Cancel();
        }

        var processor = CreateProcessor(fixture, helper, sender);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => processor.ProcessNextAsync(cancellation.Token));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            cancelBeforeClaim
                ? WorkspaceInvitationDeliveryStatus.Pending
                : WorkspaceInvitationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(
            cancelBeforeClaim ? 0 : 1,
            stored.AttemptCount);

        Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);

        Assert.Equal(
            cancelBeforeClaim ? 0 : 1,
            sender.Attempts);
    }

    private sealed class CancellingSender(
        CancellationTokenSource cancellation) : IEmailSender
    {
        public int Attempts { get; private set; }

        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            Attempts++;
            cancellation.Cancel();
            cancellationToken.ThrowIfCancellationRequested();

            return Task.CompletedTask;
        }
    }
}

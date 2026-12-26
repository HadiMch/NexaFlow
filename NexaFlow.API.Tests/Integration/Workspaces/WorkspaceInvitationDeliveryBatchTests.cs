using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryBatchTests
{
    [Theory]
    [InlineData(false, 2, 0)]
    [InlineData(true, 1, 1)]
    [InlineData(true, 2, 2)]
    [InlineData(true, 10, 2)]
    public async Task Batch_RespectsConfigurationAndQueueLimits(
        bool enabled,
        int batchSize,
        int expectedProcessed)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invitation-batch");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        using var scope = fixture.CreateIndependentScope();

        var issuance = scope.ServiceProvider
            .GetRequiredService<WorkspaceInvitationIssuanceService>();

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created,
            await issuance.IssueAsync(
                workspace.Id,
                owner.Id,
                "first-batch@example.com"));

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created,
            await issuance.IssueAsync(
                workspace.Id,
                owner.Id,
                "second-batch@example.com"));

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions
            {
                Enabled = enabled,
                BatchSize = batchSize
            });

        var processor =
            new WorkspaceInvitationDeliveryBatchProcessor(
                scope.ServiceProvider
                    .GetRequiredService<IServiceScopeFactory>(),
                options);

        Assert.Equal(
            expectedProcessed,
            await processor.ProcessBatchAsync());

        Assert.Equal(
            expectedProcessed,
            fixture.EmailSender.Messages.Count);

        fixture.Db.ChangeTracker.Clear();

        var deliveries = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .Where(item =>
                item.Invitation.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(2, deliveries.Count);

        Assert.Equal(
            expectedProcessed,
            deliveries.Count(item =>
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Delivered));

        Assert.Equal(
            2 - expectedProcessed,
            deliveries.Count(item =>
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Pending));

        foreach (var delivery in deliveries)
        {
            if (delivery.Status ==
                WorkspaceInvitationDeliveryStatus.Delivered)
            {
                Assert.Null(delivery.ProtectedToken);
                Assert.Null(delivery.LeaseId);
                Assert.Equal(1, delivery.AttemptCount);
            }
            else
            {
                Assert.NotNull(delivery.ProtectedToken);
                Assert.Equal(0, delivery.AttemptCount);
            }
        }
    }
}

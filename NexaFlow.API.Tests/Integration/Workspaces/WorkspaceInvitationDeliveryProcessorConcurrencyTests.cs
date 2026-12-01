using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryProcessorConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelledDelivery_CannotBeOverwrittenByStaleWorker(
        bool smtpFailure)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("processor-race");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        helper.AssignToken(fixture, delivery);

        await fixture.Db.SaveChangesAsync();

        var replacementStamp = Guid.NewGuid();

        var sender = new CallbackSender(async ct =>
        {
            using var scope = fixture.CreateIndependentScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            await using var transaction =
                await db.Database.BeginTransactionAsync(ct);

            await db.WorkspaceInvitations
                .Where(item => item.Id == delivery.InvitationId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.RevokedAt,
                        (DateTime?)helper.Queue.Now)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        Guid.NewGuid()),
                    ct);

            var affected = await db.WorkspaceInvitationDeliveries
                .Where(item =>
                    item.Id == delivery.Id &&
                    item.Status ==
                        WorkspaceInvitationDeliveryStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.Status,
                        WorkspaceInvitationDeliveryStatus.Cancelled)
                    .SetProperty(
                        item => item.CancelledAt,
                        (DateTime?)helper.Queue.Now)
                    .SetProperty(
                        item => item.ProtectedToken,
                        (string?)null)
                    .SetProperty(
                        item => item.LeaseId,
                        (Guid?)null)
                    .SetProperty(
                        item => item.LeaseExpiresAt,
                        (DateTime?)null)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        replacementStamp),
                    ct);

            Assert.Equal(1, affected);

            await transaction.CommitAsync(ct);

            if (smtpFailure)
            {
                throw new EmailDeliveryException();
            }
        });

        var processor = CreateProcessor(fixture, helper, sender);

        Assert.Equal(
            WorkspaceInvitationDeliveryProcessingResult.LeaseLost,
            await processor.ProcessNextAsync());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            stored.Status);

        Assert.Equal(replacementStamp, stored.ConcurrencyStamp);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Equal(1, sender.Attempts);
    }

    private sealed class CallbackSender(
        Func<CancellationToken, Task> callback) : IEmailSender
    {
        public int Attempts { get; private set; }

        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            Attempts++;

            return callback(cancellationToken);
        }
    }
}

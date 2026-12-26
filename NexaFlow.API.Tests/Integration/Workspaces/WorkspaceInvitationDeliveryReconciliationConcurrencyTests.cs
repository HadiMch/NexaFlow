using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryReconciliationConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentReconciliation_CancelsDeliveryOnlyOnce(
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "reconciliation-concurrency");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        invitation.RevokedAt = helper.Now;

        if (processing)
        {
            MarkProcessing(delivery);
        }

        await fixture.Db.SaveChangesAsync();

        var interceptor =
            new WorkspaceInvitationDeliveryClaimInterceptor();

        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(dbOptions);
        await using var secondDb = new AppDbContext(dbOptions);

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions());

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var first =
            new WorkspaceInvitationDeliveryReconciliationService(
                firstDb, options, helper.Clock)
            .ReconcileAsync(timeout.Token);

        var second =
            new WorkspaceInvitationDeliveryReconciliationService(
                secondDb, options, helper.Clock)
            .ReconcileAsync(timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(first, second);
        }

        var results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Sum());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            stored.Status);

        Assert.Equal(helper.Now, stored.CancelledAt);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }
}

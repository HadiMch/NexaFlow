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
public sealed class WorkspaceInvitationDeliveryRecoveryConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentRecovery_UpdatesDeliveryOnlyOnce(
        bool exhausted)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "recovery-concurrency");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        MarkProcessing(delivery);

        delivery.LastAttemptAt = helper.Now.AddMinutes(-3);
        delivery.LeaseExpiresAt = helper.Now.AddSeconds(-1);
        delivery.AttemptCount = exhausted ? 5 : 1;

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

        WorkspaceInvitationDeliveryRecoveryService CreateService(
            AppDbContext db) =>
            new(
                db,
                new WorkspaceInvitationRetryDelayCalculator(options),
                options,
                helper.Clock);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var first = CreateService(firstDb)
            .RecoverAsync(timeout.Token);

        var second = CreateService(secondDb)
            .RecoverAsync(timeout.Token);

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
            exhausted
                ? WorkspaceInvitationDeliveryStatus.Failed
                : WorkspaceInvitationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(delivery.AttemptCount, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);

        if (exhausted)
        {
            Assert.Null(stored.ProtectedToken);
        }
        else
        {
            Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
            Assert.Equal(helper.Now.AddSeconds(30), stored.NextAttemptAt);
        }
    }
}

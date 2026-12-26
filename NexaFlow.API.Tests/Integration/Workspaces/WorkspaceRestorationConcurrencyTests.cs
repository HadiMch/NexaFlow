using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceRestorationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRestoration_OnlyOneRequestSucceeds()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-concurrency");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await MarkPendingAsync(fixture, workspace.Id, owner.Id);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<WorkspaceRestorationResult?> RestoreAsync(
            AppDbContext db)
        {
            await start.Task;

            return await new WorkspaceRestorationService(
                db,
                TimeProvider.System)
                .RestoreAsync(
                    workspace.Id,
                    owner.Id,
                    CancellationToken.None);
        }

        var first = RestoreAsync(firstDb);
        var second = RestoreAsync(secondDb);

        start.TrySetResult();

        var results = await Task.WhenAll(first, second);

        Assert.Single(results, result => result is not null);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            stored.LifecycleStatus);

        Assert.Null(stored.DeletionRequestedAt);
        Assert.Null(stored.PurgeEligibleAt);
        Assert.Null(stored.DeletionRequestedByUserId);

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
    }
}

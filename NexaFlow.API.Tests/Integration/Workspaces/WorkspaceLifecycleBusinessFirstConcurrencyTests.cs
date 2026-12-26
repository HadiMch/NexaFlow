using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleBusinessFirstConcurrencyTests
{
    [Fact]
    public async Task BusinessMutationHoldsLock_DeletionWaitsUntilCommit()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("business-first-lock");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var appName = $"NexaFlowLifecycleTest_{Guid.NewGuid():N}";

        var lockInterceptor =
            new WorkspaceLifecycleLockAcquiredInterceptor();

        var mutationOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(lockInterceptor)
            .Options;

        var transitionInterceptor =
            new WorkspaceLifecycleTransitionStartedInterceptor();

        var connectionString = new NpgsqlConnectionStringBuilder(
            fixture.Db.Database.GetConnectionString()!)
        {
            ApplicationName = appName
        }.ConnectionString;

        var transitionOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(transitionInterceptor)
            .Options;

        await using var mutationDb = new AppDbContext(mutationOptions);
        await using var transitionDb = new AppDbContext(transitionOptions);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var mutationTask = new CustomerWriteService(mutationDb)
            .CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Business First Customer",
                    Email = "business-first@example.com"
                },
                timeout.Token);

        Task<int>? transitionTask = null;

        try
        {
            await lockInterceptor.WaitUntilAcquiredAsync(timeout.Token);

            var now = DateTime.UtcNow;

            transitionTask = transitionDb.Workspaces
                .Where(item =>
                    item.Id == workspace.Id &&
                    item.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.LifecycleStatus,
                        WorkspaceLifecycleStatus.PendingDeletion)
                    .SetProperty(
                        item => item.DeletionRequestedAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.PurgeEligibleAt,
                        (DateTime?)now.AddDays(30))
                    .SetProperty(
                        item => item.DeletionRequestedByUserId,
                        owner.Id),
                    timeout.Token);

            await transitionInterceptor.WaitUntilStartedAsync(
                timeout.Token);

            var blockingConfirmed = false;

            while (!timeout.IsCancellationRequested)
            {
                blockingConfirmed = await fixture.Db.Database
                    .SqlQuery<bool>($"""
                        SELECT EXISTS (
                            SELECT 1
                            FROM pg_stat_activity AS waiting
                            WHERE waiting.application_name = {appName}
                              AND cardinality(
                                  pg_blocking_pids(waiting.pid)
                              ) > 0
                        ) AS "Value"
                        """)
                    .SingleAsync(timeout.Token);

                if (blockingConfirmed)
                {
                    break;
                }

                await Task.Delay(25, timeout.Token);
            }

            Assert.True(
                blockingConfirmed,
                "PostgreSQL did not report the expected blocking relationship.");
        }
        finally
        {
            lockInterceptor.Release();
        }

        var customer = await mutationTask.WaitAsync(
            TimeSpan.FromSeconds(30));

        Assert.NotNull(transitionTask);

        var updated = await transitionTask.WaitAsync(
            TimeSpan.FromSeconds(30));

        Assert.Equal(1, updated);
        Assert.True(customer.Id > 0);

        mutationDb.ChangeTracker.Clear();
        transitionDb.ChangeTracker.Clear();
        fixture.Db.ChangeTracker.Clear();

        var storedWorkspace = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            storedWorkspace.LifecycleStatus);

        Assert.Equal(owner.Id, storedWorkspace.DeletionRequestedByUserId);

        Assert.True(await fixture.Db.Customers
            .AsNoTracking()
            .AnyAsync(item =>
                item.Id == customer.Id &&
                item.WorkspaceId == workspace.Id &&
                item.Email == "business-first@example.com"));

        Assert.Null(mutationDb.Database.CurrentTransaction);
        Assert.Null(transitionDb.Database.CurrentTransaction);
        Assert.Empty(mutationDb.ChangeTracker.Entries());
        Assert.Empty(transitionDb.ChangeTracker.Entries());
    }
}

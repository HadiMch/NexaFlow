using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityEventRetentionWorkerTests
{
    [Fact]
    public async Task TestingEnvironment_DoesNotRegisterRetentionWorker()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        Assert.Empty(
            scope.ServiceProvider
                .GetServices<IHostedService>()
                .OfType<AccountSecurityEventRetentionWorker>());
    }

    [Fact]
    public async Task Worker_DeletesAtMostTenBatchesPerExecution()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("worker-limit");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var batchSize = AccountSecurityEventRetentionService.BatchSize;

        for (var index = 0; index < batchSize * 10 + 5; index++)
        {
            var item = writer.Add(
                user.Id,
                AccountSecurityEventType.SignInSucceeded);

            item.OccurredAt = DateTime.UtcNow.AddDays(-91);
        }

        await db.SaveChangesAsync();

        using var worker = new AccountSecurityEventRetentionWorker(
            scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<AccountSecurityEventRetentionWorker>.Instance);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(60));

        await worker.StartAsync(timeout.Token);

        try
        {
            while (true)
            {
                var remaining = await fixture.Db.AccountSecurityEvents
                    .AsNoTracking()
                    .CountAsync(
                        item => item.UserId == user.Id,
                        timeout.Token);

                if (remaining == 5)
                {
                    break;
                }

                await Task.Delay(50, timeout.Token);
            }
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }

        Assert.NotNull(worker.ExecuteTask);
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);

        Assert.Equal(
            5,
            await fixture.Db.AccountSecurityEvents
                .CountAsync(item => item.UserId == user.Id));
    }
    [Fact]
    public async Task Worker_DeletesObsoleteEventsAtStartup()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "activity-worker-startup");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var obsolete = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded);

        obsolete.OccurredAt = DateTime.UtcNow.AddDays(-91);

        var recent = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded);

        await db.SaveChangesAsync();

        using var worker = new AccountSecurityEventRetentionWorker(
            scope.ServiceProvider
                .GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<AccountSecurityEventRetentionWorker>.Instance);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));

        await worker.StartAsync(timeout.Token);

        try
        {
            while (await db.AccountSecurityEvents
                .AsNoTracking()
                .AnyAsync(
                    item => item.Id == obsolete.Id,
                    timeout.Token))
            {
                await Task.Delay(50, timeout.Token);
            }

            Assert.True(await db.AccountSecurityEvents
                .AsNoTracking()
                .AnyAsync(
                    item => item.Id == recent.Id,
                    timeout.Token));
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }

        Assert.NotNull(worker.ExecuteTask);
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }
}

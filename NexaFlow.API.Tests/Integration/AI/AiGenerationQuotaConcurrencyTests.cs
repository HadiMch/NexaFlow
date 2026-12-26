using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationQuotaConcurrencyTests
{
    [Theory]
    [InlineData(1, 100)]
    [InlineData(100, 1)]
    public async Task ConcurrentReservationsCannotExceedQuota(
        int accountLimit,
        int workspaceLimit)
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumDailyGenerationsPerAccount =
            accountLimit;

        fixture.Settings.MaximumDailyGenerationsPerWorkspace =
            workspaceLimit;

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var gate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var attempts = Enumerable.Range(0, 8)
            .Select(async _ =>
            {
                using var independent =
                    fixture.CreateIndependentScope();

                var db = independent.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await gate.Task.WaitAsync(timeout.Token);

                return await new AiConversationMutationTransaction(db)
                    .ExecuteAsync(
                        fixture.Scope,
                        async () =>
                        {
                            var service =
                                new AiGenerationUsageReservationService(
                                    db,
                                    fixture.Clock,
                                    fixture.Configuration);

                            var reserved =
                                await service.TryReserveAsync(
                                    fixture.Scope,
                                    Guid.NewGuid(),
                                    Guid.NewGuid(),
                                    Guid.NewGuid(),
                                    false,
                                    timeout.Token);

                            if (reserved)
                            {
                                await db.SaveChangesAsync(
                                    timeout.Token);
                            }

                            return reserved;
                        },
                        false,
                        timeout.Token);
            })
            .ToArray();

        gate.SetResult();

        var results = await Task.WhenAll(attempts);

        Assert.Single(results, result => result);

        Assert.Equal(1,
            await fixture.Db.Set<AiGenerationUsage>()
                .CountAsync(item =>
                    item.UserId == fixture.Scope.UserId));
    }
}

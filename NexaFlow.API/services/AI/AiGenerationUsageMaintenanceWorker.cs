using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiGenerationUsageMaintenanceWorker(
    IServiceScopeFactory scopes,
    IOptions<AiConversationOptions> options,
    ILogger<AiGenerationUsageMaintenanceWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!options.Value.UsageMaintenanceEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(5));

        do
        {
            try
            {
                using var scope = scopes.CreateScope();

                var maintenance = scope.ServiceProvider
                    .GetRequiredService<
                        AiGenerationUsageMaintenanceService>();

                await maintenance.RecoverAsync(stoppingToken);
                await maintenance.PurgeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "AI usage maintenance failed: {Type}",
                    exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

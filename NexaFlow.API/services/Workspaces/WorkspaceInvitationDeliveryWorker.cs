using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkspaceInvitationDeliveryOptions> options,
    TimeProvider timeProvider,
    ILogger<WorkspaceInvitationDeliveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            return;
        }

        var processor =
            new WorkspaceInvitationDeliveryBatchProcessor(
                scopeFactory, options);

        var interval = TimeSpan.FromSeconds(
            settings.PollingIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await processor.ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "Workspace invitation delivery batch failed. " +
                    "Exception type: {ExceptionType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(
                    interval,
                    timeProvider,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}

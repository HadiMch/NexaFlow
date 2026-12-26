using Microsoft.Extensions.DependencyInjection;

namespace NexaFlow.API.Services.AI;

public sealed class AiStreamingAuthorizationMonitor(
    IServiceScopeFactory scopeFactory)
{
    public async Task MonitorAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid sessionId,
        CancellationTokenSource generation,
        CancellationToken stoppingToken)
    {
        using var timer =
            new PeriodicTimer(TimeSpan.FromSeconds(2));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await using var services =
                    scopeFactory.CreateAsyncScope();

                var sessions = services.ServiceProvider
                    .GetRequiredService<
                        AiStreamingSessionAuthorizationService>();

                var conversations = services.ServiceProvider
                    .GetRequiredService<
                        AiConversationStreamingAuthorizationService>();

                var authorized =
                    await sessions.IsAuthorizedAsync(
                        sessionId, scope.UserId, stoppingToken) &&
                    await conversations.IsAuthorizedAsync(
                        scope, conversationId, stoppingToken);

                if (!authorized)
                {
                    await generation.CancelAsync();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
        }
        catch
        {
            await generation.CancelAsync();
            throw;
        }
    }
}

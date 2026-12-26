using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationKeyStartupValidator(
    IServiceProvider services,
    IOptions<AiConversationOptions> options)
    : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (options.Value.Enabled)
        {
            _ = services.GetRequiredService<
                AiConversationKeyProvider>();
        }

        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken ct)
        => Task.CompletedTask;

    public Task StartedAsync(CancellationToken ct)
        => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken ct)
        => Task.CompletedTask;

    public Task StopAsync(CancellationToken ct)
        => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken ct)
        => Task.CompletedTask;
}

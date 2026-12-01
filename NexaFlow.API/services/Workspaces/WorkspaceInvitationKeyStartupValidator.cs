using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationKeyStartupValidator(
    IServiceProvider services,
    IOptions<WorkspaceInvitationDeliveryOptions> deliveryOptions)
    : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken ct)
    {
        return ValidateAsync(ct);
    }

    public Task StartAsync(CancellationToken ct)
    {
        return ValidateAsync(ct);
    }

    public Task StartedAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task StoppingAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task StoppedAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    private Task ValidateAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (deliveryOptions.Value.Enabled)
        {
            _ = services.GetRequiredService<
                WorkspaceInvitationKeyProvider>();
        }

        return Task.CompletedTask;
    }
}

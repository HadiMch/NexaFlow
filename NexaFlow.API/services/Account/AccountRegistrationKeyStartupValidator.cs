using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationKeyStartupValidator(
    IServiceProvider services,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    IOptions<AccountRegistrationOptions> registrationOptions)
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

        if (registrationOptions.Value.Enabled &&
            !deliveryOptions.Value.Enabled)
        {
            throw new InvalidOperationException(
                "Registration requires enabled verification email delivery.");
        }

        if (deliveryOptions.Value.Enabled)
        {
            _ = services.GetRequiredService<
                AccountRegistrationKeyProvider>();
        }

        return Task.CompletedTask;
    }
}

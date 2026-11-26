using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

internal static class PasswordResetWorkerTestHelper
{
    internal static PasswordResetRequestWorker CreateWorker(
        PasswordResetRequestQueue queue,
        IServiceProvider provider,
        bool enabled = true)
    {
        return new PasswordResetRequestWorker(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityOptions
                {
                    PasswordResetEnabled = enabled
                }),
            NullLogger<PasswordResetRequestWorker>.Instance);
    }
}

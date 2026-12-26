using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    private void ConfigureRegistrationTestDependencies(
        IServiceCollection services)
    {
        if (!_enableAccountRegistration)
        {
            return;
        }

        services.RemoveAll<IOptions<AccountRegistrationOptions>>();

        services.AddSingleton<IOptions<AccountRegistrationOptions>>(
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = true,
                    CleanupEnabled = false
                }));

        services.RemoveAll<
            IOptions<AccountRegistrationDeliveryOptions>>();

        services.AddSingleton<
            IOptions<AccountRegistrationDeliveryOptions>>(
                Microsoft.Extensions.Options.Options.Create(
                    new AccountRegistrationDeliveryOptions
                    {
                        Enabled = true
                    }));

        var hostedServices = services
            .Where(item =>
                item.ServiceType == typeof(IHostedService) &&
                (item.ImplementationType ==
                    typeof(AccountRegistrationDeliveryWorker) ||
                 item.ImplementationType ==
                    typeof(AccountRegistrationCleanupWorker) ||
                 item.ImplementationType ==
                    typeof(AccountRegistrationKeyStartupValidator)))
            .ToArray();

        foreach (var descriptor in hostedServices)
        {
            services.Remove(descriptor);
        }

        var keyProvider =
            new EphemeralDataProtectionProvider();

        services.RemoveAll<AccountRegistrationTokenProtector>();

        services.AddScoped(provider =>
            new AccountRegistrationTokenProtector(
                keyProvider,
                provider.GetRequiredService<
                    AccountRegistrationTokenService>()));
    }
}

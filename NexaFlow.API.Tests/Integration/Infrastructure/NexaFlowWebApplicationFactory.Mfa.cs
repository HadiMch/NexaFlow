using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    private void ConfigureMfaTestDependencies(
        IServiceCollection services)
    {
        services.RemoveAll<IOptions<AccountMfaOptions>>();

        services.AddSingleton<IOptions<AccountMfaOptions>>(
            Microsoft.Extensions.Options.Options.Create(
                new AccountMfaOptions
                {
                    Enabled = _enableAccountMfa
                }));

        if (!_enableAccountMfa)
            return;

        var hostedServices = services
            .Where(item =>
                item.ServiceType == typeof(IHostedService) &&
                item.ImplementationType ==
                    typeof(AccountMfaKeyStartupValidator))
            .ToArray();

        foreach (var descriptor in hostedServices)
            services.Remove(descriptor);

        var provider = new EphemeralDataProtectionProvider();

        services.RemoveAll<AccountMfaKeyProtector>();

        services.AddSingleton(
            new AccountMfaKeyProtector(provider));
    }
}

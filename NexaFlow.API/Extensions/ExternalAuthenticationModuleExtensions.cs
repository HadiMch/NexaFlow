using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Extensions;

public static class ExternalAuthenticationModuleExtensions
{
    public static IServiceCollection AddExternalAuthenticationModule(
        this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.AddExternalAuthenticationProviders(configuration);

        services.AddOptions<ExternalAuthenticationOptions>()
            .BindConfiguration(ExternalAuthenticationOptions.SectionName)
            .ValidateOnStart();

        services.AddSingleton<
            IValidateOptions<ExternalAuthenticationOptions>,
            ExternalAuthenticationOptionsValidator>();

        services.AddSingleton<ExternalAuthenticationTokenService>();

        services.AddSingleton<ExternalAuthenticationStartTicketService>(sp =>
        {
            var protector = sp
                .GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(
                    "NexaFlow.ExternalAuthentication.StartTicket.v1")
                .ToTimeLimitedDataProtector();

            return new ExternalAuthenticationStartTicketService(
                protector,
                sp.GetRequiredService<ExternalAuthenticationTokenService>());
        });

        services.AddSingleton<ExternalAuthenticationProviderAvailability>();

        services.TryAddScoped<AccountMfaAccountLock>();
        services.TryAddScoped<AccountMfaSessionEligibility>();
        services.AddScoped<ExternalAuthenticationLoginService>();
        services.AddScoped<ExternalAuthenticationAccountManagementService>();
        services.AddSingleton<ExternalAuthenticationFrontendRedirect>();
        services.AddScoped<ExternalAuthenticationOperationIssuer>();
        services.AddScoped<ExternalAuthenticationOperationConsumer>();
        services.AddScoped<ExternalAuthenticationOperationCleanup>();

        return services;
    }
}

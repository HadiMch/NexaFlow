using NexaFlow.API.Services.Account;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Extensions;

public static class AccountSecurityNotificationModuleExtensions
{
    public static IServiceCollection
        AddAccountSecurityNotificationModule(
            this IServiceCollection services,
            IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<AccountSecurityNotificationOptions>,
            AccountSecurityNotificationOptionsValidator>();

        services.AddOptions<AccountSecurityNotificationOptions>()
            .Bind(configuration.GetSection(
                AccountSecurityNotificationOptions.SectionName))
            .ValidateOnStart();

        services.AddHostedService<AccountSecurityNotificationWorker>();

        return services;
    }
}
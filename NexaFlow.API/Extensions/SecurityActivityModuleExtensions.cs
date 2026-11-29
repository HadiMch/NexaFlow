using Microsoft.Extensions.DependencyInjection.Extensions;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Extensions;

public static class SecurityActivityModuleExtensions
{
    public static IServiceCollection AddSecurityActivityModule(
        this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddScoped<AccountSecurityEventWriter>();
        services.AddScoped<AccountSecurityEventReadService>();
        services.AddScoped<AccountFailedSignInEventService>();
        services.AddScoped<AccountLockoutEventService>();
        services.AddScoped<AccountSecurityEventRetentionService>();


        return services;
    }
}

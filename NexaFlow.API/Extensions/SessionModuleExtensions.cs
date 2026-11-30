using Microsoft.Extensions.DependencyInjection.Extensions;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Extensions;

public static class SessionModuleExtensions
{
    public static IServiceCollection AddSessionModule(
        this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddScoped<AccountSessionCreationService>();
        services.AddScoped<AccountSessionRetentionService>();
        services.AddScoped<AccountSessionActivityService>();
        services.AddScoped<AccountSessionReadService>();
        services.AddScoped<AccountSessionSignInService>();
        services.AddScoped<AuthenticatedUserResponseService>();
        services.AddScoped<AccountSessionValidationService>();
        services.AddScoped<AccountSessionStaleCookieService>();
        services.AddScoped<AccountSessionRevocationService>();
        services.AddScoped<AccountSessionAuditedRevocationService>();

        return services;
    }
}

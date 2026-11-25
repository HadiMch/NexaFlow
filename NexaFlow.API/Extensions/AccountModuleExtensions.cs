using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Extensions;

public static class AccountModuleExtensions
{
    public static IServiceCollection AddAccountModule(
        this IServiceCollection services)
    {
        services.AddScoped<AccountProfileService>();
        services.AddScoped<AccountPasswordService>();

        return services;
    }
}
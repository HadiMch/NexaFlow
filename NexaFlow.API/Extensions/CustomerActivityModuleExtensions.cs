using NexaFlow.API.Services.CustomerActivities;

namespace NexaFlow.API.Extensions;

public static class CustomerActivityModuleExtensions
{
    public static IServiceCollection AddCustomerActivityModule(
        this IServiceCollection services)
    {
        services.AddScoped<CustomerActivityReadService>();
        services.AddScoped<CustomerActivityWriteService>();

        return services;
    }
}
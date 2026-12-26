
using NexaFlow.API.Services.Customers;

namespace NexaFlow.API.Extensions;

public static class CustomerModuleExtensions
{
    public static IServiceCollection AddCustomerModule(this IServiceCollection services)
    {
        services.AddScoped<CustomerReadService>();
        services.AddScoped<CustomerWriteService>();

        return services;
    }
}
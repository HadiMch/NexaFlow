
using NexaFlow.API.Services.Products;

namespace NexaFlow.API.Extensions;

public static class ProductModuleExtensions
{
    public static IServiceCollection AddProductModule(
        this IServiceCollection services)
    {
        services.AddScoped<ProductReadService>();
        services.AddScoped<ProductWriteService>();

        return services;
    }
}

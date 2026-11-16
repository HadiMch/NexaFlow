
using NexaFlow.API.Services.Tasks;

namespace NexaFlow.API.Extensions;

public static class BusinessTaskModuleExtensions
{
    public static IServiceCollection AddBusinessTaskModule(
        this IServiceCollection services)
    {
        services.AddScoped<BusinessTaskReadService>();
        services.AddScoped<BusinessTaskWriteService>();
        services.AddScoped<BusinessTaskStatsService>();

        return services;
    }
}

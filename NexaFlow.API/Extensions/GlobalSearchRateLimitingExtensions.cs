using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class GlobalSearchRateLimitingExtensions
{
    public const string PolicyName = "global-search";
    public const int PermitLimit = 120;

    public static IServiceCollection AddGlobalSearchRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(PolicyName, context =>
            {
                var userId = context.User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                var key = !string.IsNullOrWhiteSpace(userId)
                    ? $"user:{userId}"
                    : $"ip:{context.Connection.RemoteIpAddress}";

                return RateLimitPartition.GetSlidingWindowLimiter(
                    key,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = PermitLimit,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 6,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
        });

        return services;
    }
}

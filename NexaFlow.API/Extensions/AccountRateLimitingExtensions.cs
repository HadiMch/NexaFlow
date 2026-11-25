using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class AccountRateLimitingExtensions
{
    public const string PasswordChangePolicy =
        "account-password-change";

    public static IServiceCollection AddAccountRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(
                PasswordChangePolicy,
                context =>
                {
                    var userId = context.User
                        .FindFirstValue(ClaimTypes.NameIdentifier);

                    var partitionKey = userId is not null
                        ? $"user:{userId}"
                        : $"ip:{context.Connection.RemoteIpAddress}";

                    return RateLimitPartition
                        .GetFixedWindowLimiter(
                            partitionKey,
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 5,
                                Window = TimeSpan.FromMinutes(15),
                                QueueLimit = 0,
                                AutoReplenishment = true
                            });
                });
        });

        return services;
    }
}
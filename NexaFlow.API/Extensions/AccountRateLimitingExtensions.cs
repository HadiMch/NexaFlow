using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class AccountRateLimitingExtensions
{
    public const string PasswordChangePolicy =
        "account-password-change";

    public const string EmailChangeRequestPolicy =
        "account-email-change-request";

    public const string EmailChangeConfirmationPolicy =
        "account-email-change-confirmation";

    public static IServiceCollection AddAccountRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(
                PasswordChangePolicy,
                context => CreatePartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                EmailChangeRequestPolicy,
                context => CreatePartition(
                    context,
                    permitLimit: 3,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                EmailChangeConfirmationPolicy,
                context => CreatePartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));
        });

        return services;
    }

    private static RateLimitPartition<string> CreatePartition(
        HttpContext context,
        int permitLimit,
        TimeSpan window)
    {
        var userId = context.User
            .FindFirstValue(ClaimTypes.NameIdentifier);

        var partitionKey = !string.IsNullOrWhiteSpace(userId)
            ? $"user:{userId}"
            : $"ip:{context.Connection.RemoteIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }
}
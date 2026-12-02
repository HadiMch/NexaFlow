using System.Security.Claims;
using System.Threading.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class WorkspaceOwnershipTransferRateLimitingExtensions
{
    public const string SensitiveOperationPolicy =
        "workspace-ownership-transfer-sensitive";

    public const string ManagementPolicy =
        "workspace-ownership-transfer-management";

    public const string ReadPolicy =
        "workspace-ownership-transfer-read";

    public static IServiceCollection AddWorkspaceOwnershipTransferRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(
                SensitiveOperationPolicy,
                context => CreatePartition(context, 5));

            options.AddPolicy(
                ManagementPolicy,
                context => CreatePartition(context, 15));

            options.AddPolicy(
                ReadPolicy,
                context => CreatePartition(context, 60));
        });

        return services;
    }

    private static RateLimitPartition<string> CreatePartition(
        HttpContext context,
        int permitLimit)
    {
        var userId = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var address = context.Connection.RemoteIpAddress;

        if (address?.IsIPv4MappedToIPv6 == true)
        {
            address = address.MapToIPv4();
        }

        var key = !string.IsNullOrWhiteSpace(userId)
            ? $"user:{userId}"
            : $"ip:{address}";

        return RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }
}

using System.Security.Claims;
using System.Threading.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class WorkspaceInvitationRateLimitingExtensions
{
    public const string IssuancePolicy =
        "workspace-invitation-issuance";

    public const string ResponsePolicy =
        "workspace-invitation-response";

    public const string PreviewPolicy =
        "workspace-invitation-preview";

    public const string ManagementPolicy =
        "workspace-invitation-management";

    public static IServiceCollection AddWorkspaceInvitationRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(
                PreviewPolicy,
                context => CreatePartition(context, 30));

            options.AddPolicy(
                IssuancePolicy,
                context => CreatePartition(context, 10));

            options.AddPolicy(
                ResponsePolicy,
                context => CreatePartition(context, 15));

            options.AddPolicy(
                ManagementPolicy,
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

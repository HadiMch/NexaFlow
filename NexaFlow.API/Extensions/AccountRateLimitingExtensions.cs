using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NexaFlow.API.Extensions;

public static class AccountRateLimitingExtensions
{
    public const string RememberedSessionPolicy =
        "account-remembered-sessions";

    public const string MfaManagementPolicy =
        "account-mfa-management";
    public const string PasskeyReadPolicy = "account-passkey-read";

    public const string MfaLoginPolicy =
        "account-mfa-login";

    public const string PasskeyLoginPolicy =
        "account-passkey-login";

    public const string AccountDeactivationPolicy =
        "account-deactivation";

    public const string PasswordChangePolicy =
        "account-password-change";

    public const string EmailChangeRequestPolicy =
        "account-email-change-request";

    public const string EmailChangeConfirmationPolicy =
        "account-email-change-confirmation";

    public const string PasswordResetRequestPolicy =
        "account-password-reset-request";

    public const string PasswordResetConfirmationPolicy =
        "account-password-reset-confirmation";

    public const string RegistrationSubmissionPolicy =
        "account-registration-submission";

    public const string RegistrationConfirmationPolicy =
        "account-registration-confirmation";

    public const string RegistrationResendPolicy =
        "account-registration-resend";

    public static IServiceCollection AddAccountRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(
                RememberedSessionPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 20,
                    window: TimeSpan.FromMinutes(5)));

            options.AddPolicy(
                MfaManagementPolicy,
                context => CreatePartition(
                    context,
                    permitLimit: 10,
                    window: TimeSpan.FromMinutes(5)));

            options.AddPolicy(PasskeyReadPolicy, context => CreatePartition(context, permitLimit: 60, window: TimeSpan.FromMinutes(5)));

            options.AddPolicy(
                MfaLoginPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 20,
                    window: TimeSpan.FromMinutes(5)));
            options.AddPolicy(
                            PasskeyLoginPolicy,
                            context => CreateIpPartition(
                                context,
                                permitLimit: 10,
                                window: TimeSpan.FromMinutes(5)));

            options.AddPolicy(
                RegistrationSubmissionPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                RegistrationConfirmationPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 10,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                RegistrationResendPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                PasswordResetRequestPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                PasswordResetConfirmationPolicy,
                context => CreateIpPartition(
                    context,
                    permitLimit: 10,
                    window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(
                AccountDeactivationPolicy,
                context => CreatePartition(
                    context,
                    permitLimit: 5,
                    window: TimeSpan.FromMinutes(15)));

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

    private static RateLimitPartition<string> CreateIpPartition(
        HttpContext context,
        int permitLimit,
        TimeSpan window)
    {
        var address = context.Connection.RemoteIpAddress;

        if (address?.IsIPv4MappedToIPv6 == true)
        {
            address = address.MapToIPv4();
        }

        var partitionKey = address is null
            ? "ip:unknown"
            : $"ip:{address}";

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

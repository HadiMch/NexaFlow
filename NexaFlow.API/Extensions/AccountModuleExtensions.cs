using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Extensions;

public static class AccountModuleExtensions
{
    public static IServiceCollection AddAccountModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<AccountSecurityOptions>,
            AccountSecurityOptionsValidator>();

        services.AddOptions<AccountSecurityOptions>()
            .Bind(configuration.GetSection(
                AccountSecurityOptions.SectionName))
            .ValidateOnStart();

        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddScoped<AccountProfileService>();
        services.AddScoped<AccountPasswordService>();

        services.AddScoped<AccountVerificationLinkBuilder>();
        services.AddScoped<AccountVerificationTokenService>();
        services.AddScoped<AccountEmailMessageFactory>();

        services.AddScoped<AccountPasswordVerificationService>();
        services.AddScoped<PendingEmailChangeFactory>();
        services.AddScoped<PendingEmailChangeStore>();
        services.AddScoped<EmailChangeRequestService>();
        services.AddScoped<EmailChangeConfirmationValidator>();

        services.AddScoped<EmailChangeRequestConsumer>();
        services.AddScoped<EmailChangeIdentityUpdater>();
        services.AddScoped<EmailChangeConfirmationService>();

        return services;
    }
}
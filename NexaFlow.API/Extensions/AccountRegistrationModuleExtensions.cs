using NexaFlow.API.Services.Account;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Extensions;

public static class AccountRegistrationModuleExtensions
{
    public static IServiceCollection AddAccountRegistrationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<AccountRegistrationOptions>,
            AccountRegistrationOptionsValidator>();

        services.AddOptions<AccountRegistrationOptions>()
            .Bind(configuration.GetSection(
                AccountRegistrationOptions.SectionName))
            .ValidateOnStart();

        services.AddScoped<AccountRegistrationTokenService>();
        services.AddScoped<PendingAccountRegistrationFactory>();
        services.AddScoped<AccountRegistrationUserFactory>();
        services.AddScoped<AlreadyRegisteredNotificationService>();
        services.AddScoped<AccountRegistrationSubmissionService>();
        services.AddScoped<AccountRegistrationAvailability>();
        services.AddScoped<AccountRegistrationConfirmationValidator>();
        services.AddScoped<AccountRegistrationRequestConsumer>();
        services.AddScoped<AccountRegistrationIdentityUpdater>();
        services.AddScoped<AccountRegistrationWorkspaceProvisioner>();
        services.AddScoped<AccountRegistrationDeliveryCancellationService>();
        services.AddScoped<AccountRegistrationConfirmationService>();
        services.AddScoped<AccountRegistrationRequestReplacementService>();
        services.AddScoped<AccountRegistrationResendService>();
        services.AddScoped<AccountRegistrationCleanupService>();

        services.AddSingleton<
            IValidateOptions<AccountRegistrationDeliveryOptions>,
            AccountRegistrationDeliveryOptionsValidator>();

        services.AddOptions<AccountRegistrationDeliveryOptions>()
            .Bind(configuration.GetSection(
                AccountRegistrationDeliveryOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<
            IValidateOptions<AccountRegistrationKeyOptions>,
            AccountRegistrationKeyOptionsValidator>();

        services.AddOptions<AccountRegistrationKeyOptions>()
            .Bind(configuration.GetSection(
                AccountRegistrationKeyOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<AccountRegistrationKeyProviderFactory>();

        services.AddSingleton<AccountRegistrationKeyProvider>(
            provider => provider.GetRequiredService<
                AccountRegistrationKeyProviderFactory>().Create());

        services.AddHostedService<AccountRegistrationKeyStartupValidator>();

        services.AddScoped<AccountRegistrationTokenProtector>(
            provider => new AccountRegistrationTokenProtector(
                provider.GetRequiredService<
                    AccountRegistrationKeyProvider>().Provider,
                provider.GetRequiredService<
                    AccountRegistrationTokenService>()));

        services.AddScoped<AccountRegistrationDeliveryWriter>();
        services.AddScoped<AccountRegistrationDeliveryClaimService>();
        services.AddScoped<AccountRegistrationDeliveryCompletionService>();
        services.AddScoped<AccountRegistrationDeliveryFailureService>();
        services.AddScoped<AccountRegistrationDeliveryRecoveryService>();
        services.AddScoped<AccountRegistrationDeliveryReconciliationService>();
        services.AddScoped<AccountRegistrationEmailMessageFactory>();
        services.AddScoped<AccountRegistrationDeliveryEligibilityService>();
        services.AddScoped<AccountRegistrationDeliveryPreparationService>();
        services.AddScoped<AccountRegistrationDeliveryProcessor>();
        services.AddScoped<AccountRegistrationDeliveryRetentionService>();
        services.AddSingleton<AccountRegistrationDeliveryBatchProcessor>();
        services.AddHostedService<AccountRegistrationDeliveryWorker>();
        services.AddHostedService<AccountRegistrationCleanupWorker>();

        return services;
    }
}

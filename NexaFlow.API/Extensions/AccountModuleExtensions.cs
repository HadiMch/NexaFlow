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

        services.AddSingleton<
            IValidateOptions<AccountProfilePhotoOptions>,
            AccountProfilePhotoOptionsValidator>();

        services.AddOptions<AccountProfilePhotoOptions>()
            .Bind(configuration.GetSection(
                AccountProfilePhotoOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<AccountProfilePhotoImageProcessor>();
        services.AddSingleton<
            IAccountProfilePhotoStorage,
            AccountProfilePhotoStorage>();

        services.AddScoped<AccountProfilePhotoService>();
        services.AddScoped<AccountProfileService>();
        services.AddScoped<AccountPasswordService>();
        services.AddScoped<AccountDeactivationOwnershipGuard>();
        services.AddScoped<AccountDeactivationService>();
        services.AddScoped<IAccountDeactivationService>(
            provider => provider.GetRequiredService<AccountDeactivationService>());
        services.AddScoped<NexaFlow.API.Services.Passkeys.AccountPasskeyDeactivationVerifier>();

        services.AddScoped<AccountVerificationLinkBuilder>();
        services.AddScoped<AccountVerificationTokenService>();
        services.AddScoped<AccountVerificationInvalidationService>();
        services.AddScoped<AccountEmailMessageFactory>();

        services.AddScoped<AccountPasswordVerificationService>();
        services.AddScoped<PendingPasswordResetFactory>();
        services.AddScoped<PasswordResetTokenService>();
        services.AddScoped<PendingPasswordResetStore>();
        services.AddScoped<PasswordResetCancellationService>();
        services.AddScoped<PasswordResetConfirmationValidator>();
        services.AddScoped<PasswordResetRequestConsumer>();
        services.AddScoped<PasswordResetIdentityUpdater>();
        services.AddScoped<PasswordResetConfirmationService>();
        services.AddScoped<PasswordResetEligibilityService>();
        services.AddScoped<PasswordResetAccountStateService>();
        services.AddSingleton<PasswordResetRequestQueue>();
        services.AddScoped<PasswordResetRequestProcessor>();

        services.AddScoped<IPasswordResetRequestProcessor>(
            provider => provider.GetRequiredService<
                PasswordResetRequestProcessor>());

        services.AddHostedService<PasswordResetRequestWorker>();
        services.AddScoped<PasswordResetSubmissionService>();
        services.AddScoped<PasswordResetEmailMessageFactory>();

        services.AddScoped<PendingEmailChangeFactory>();
        services.AddScoped<PendingEmailChangeStore>();
        services.AddScoped<AccountVerificationStateValidator>();
        services.AddScoped<AccountVerificationDeliveryValidator>();
        services.AddScoped<EmailChangeRequestService>();
        services.AddScoped<EmailChangeConfirmationValidator>();

        services.AddScoped<EmailChangeRequestConsumer>();
        services.AddScoped<EmailChangeIdentityUpdater>();
        services.AddScoped<EmailChangeConfirmationService>();

        services.AddSingleton<
            AccountSecurityNotificationMessageFactory>();

        services.AddScoped<
            AccountSecurityNotificationOutboxWriter>();

        services.AddScoped<AccountSecurityNotificationClaimService>();

        services.AddScoped<AccountSecurityNotificationLeaseService>();

        services.AddScoped<AccountSecurityNotificationCompletionService>();

        services.AddScoped<AccountSecurityNotificationRetryDelayCalculator>();

        services.AddScoped<AccountSecurityNotificationFailureService>();

        services.AddScoped<AccountSecurityNotificationRecoveryService>();

        services.AddScoped<AccountSecurityNotificationProcessor>();

        services.AddScoped<AccountSecurityNotificationRetentionService>();

        services.AddScoped<AccountSecurityNotificationReconciliationService>();

        return services;
    }
}
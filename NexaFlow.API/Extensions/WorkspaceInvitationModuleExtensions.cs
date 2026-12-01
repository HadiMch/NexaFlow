using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Extensions;

public static class WorkspaceInvitationModuleExtensions
{
    public static IServiceCollection AddWorkspaceInvitationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<WorkspaceInvitationOptions>,
            WorkspaceInvitationOptionsValidator>();

        services.AddOptions<WorkspaceInvitationOptions>()
            .Bind(configuration.GetSection(
                WorkspaceInvitationOptions.SectionName))
            .ValidateOnStart();

        services.AddScoped<WorkspaceInvitationTokenService>();
        services.AddWorkspaceInvitationKeys(configuration);

        services.AddScoped<WorkspaceInvitationTokenProtector>(
            provider => new WorkspaceInvitationTokenProtector(
                provider.GetRequiredService<
                    WorkspaceInvitationKeyProvider>().Provider,
                provider.GetRequiredService<
                    WorkspaceInvitationTokenService>()));
        services.AddScoped<WorkspaceInvitationLinkBuilder>();
        services.AddScoped<WorkspaceInvitationMessageFactory>();
        services.AddScoped<WorkspaceInvitationDeliveryWriter>();
        services.AddScoped<WorkspaceInvitationRecipientService>();
        services.AddScoped<WorkspaceInvitationFactory>();
        services.AddScoped<WorkspaceInvitationEligibilityService>();
        services.AddScoped<WorkspaceInvitationLimitService>();
        services.AddScoped<WorkspaceInvitationReplacementService>();
        services.AddScoped<WorkspaceInvitationIssuanceService>();
        services.AddScoped<WorkspaceInvitationAvailabilityService>();
        services.AddScoped<WorkspaceInvitationRecipientVerificationService>();
        services.AddScoped<WorkspaceInvitationVerificationService>();
        services.AddScoped<WorkspaceInvitationPreviewService>();
        services.AddScoped<WorkspaceInvitationResponseLockService>();
        services.AddScoped<WorkspaceInvitationDeliveryCancellationService>();
        services.AddScoped<WorkspaceInvitationResponseService>();
        services.AddScoped<WorkspaceInvitationOwnerLockService>();
        services.AddScoped<WorkspaceInvitationRevocationService>();
        services.AddScoped<WorkspaceInvitationReadService>();

        services.AddSingleton<
            IValidateOptions<WorkspaceInvitationDeliveryOptions>,
            WorkspaceInvitationDeliveryOptionsValidator>();

        services.AddOptions<WorkspaceInvitationDeliveryOptions>()
            .Bind(configuration.GetSection(
                WorkspaceInvitationDeliveryOptions.SectionName))
            .ValidateOnStart();

        services.AddScoped<WorkspaceInvitationRetryDelayCalculator>();
        services.AddScoped<WorkspaceInvitationDeliveryClaimService>();
        services.AddScoped<WorkspaceInvitationDeliveryLeaseService>();
        services.AddScoped<WorkspaceInvitationDeliveryCompletionService>();
        services.AddScoped<WorkspaceInvitationDeliveryFailureService>();
        services.AddScoped<WorkspaceInvitationDeliveryRecoveryService>();
        services.AddScoped<WorkspaceInvitationDeliveryReconciliationService>();
        services.AddScoped<WorkspaceInvitationDeliveryEligibilityService>();
        services.AddScoped<WorkspaceInvitationDeliveryPreparationService>();
        services.AddScoped<WorkspaceInvitationDeliveryProcessor>();
        services.AddScoped<WorkspaceInvitationDeliveryRetentionService>();
        services.AddSingleton<WorkspaceInvitationDeliveryBatchProcessor>();
        services.AddHostedService<WorkspaceInvitationDeliveryWorker>();

        return services;
    }
}

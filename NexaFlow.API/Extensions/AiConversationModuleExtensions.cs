using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Extensions;

public static class AiConversationModuleExtensions
{
    public static IServiceCollection AddAiConversations(
        this IServiceCollection services)
    {
        services.AddScoped<AiConversationScopeResolver>();
        services.AddScoped<AiConversationCreationService>();
        services.AddScoped<AiConversationReadService>();
        services.AddScoped<AiConversationManagementService>();
        services.AddScoped<AiConversationHistoryService>();
        services.AddScoped<AiConversationSnapshotService>();
        services.AddScoped<AiConversationTurnWriter>();

        services.AddScoped<AiConversationCompletedRequestService>();

        services.AddOptions<NexaFlow.API.Options.AiConversationOptions>()
            .BindConfiguration(
                NexaFlow.API.Options.AiConversationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<NexaFlow.API.Options.AiConversationKeyOptions>()
            .BindConfiguration(
                NexaFlow.API.Options.AiConversationKeyOptions.SectionName)
            .ValidateOnStart();

        services.AddSingleton<
            Microsoft.Extensions.Options.IValidateOptions<
                NexaFlow.API.Options.AiConversationKeyOptions>,
            NexaFlow.API.Options.AiConversationKeyOptionsValidator>();

        services.AddSingleton<AiConversationKeyProviderFactory>();

        services.AddSingleton<AiConversationKeyProvider>(sp =>
            sp.GetRequiredService<
                AiConversationKeyProviderFactory>().Create());

        services.AddScoped<AiConversationContentProtector>(sp =>
            new AiConversationContentProtector(
                sp.GetRequiredService<
                    AiConversationKeyProvider>().Provider));

        services.AddHostedService<
            AiConversationKeyStartupValidator>();
        services.AddScoped<AiConversationMessageMapper>();

        services.AddScoped<AiConversationTitleProtector>(sp =>
            new AiConversationTitleProtector(
                sp.GetRequiredService<
                    AiConversationKeyProvider>().Provider));

        services.AddScoped<AiConversationGenerationClaimService>();
        services.AddScoped<AiConversationGenerationReleaseService>();

        services.AddScoped<AiConversationGenerationService>();
        services.AddScoped<AiGenerationUsageMaintenanceService>();
        services.AddHostedService<AiGenerationUsageMaintenanceWorker>();
        services.AddScoped<AiGenerationUsageCompletionService>();
        services.AddScoped<AiLegacyGenerationUsageService>();

        services.AddScoped<AiConversationRetentionService>();

        services.AddScoped<AiConversationStreamingAuthorizationService>();
        services.AddScoped<AiStreamingSessionAuthorizationService>();
        services.AddScoped<AiStreamingAuthorizationMonitor>();

        services.AddScoped<AiBusinessContextAvailabilityService>();

        return services;
    }
}

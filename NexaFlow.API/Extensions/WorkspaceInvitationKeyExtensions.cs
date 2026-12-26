using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Extensions;

public static class WorkspaceInvitationKeyExtensions
{
    public static IServiceCollection AddWorkspaceInvitationKeys(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<WorkspaceInvitationKeyOptions>,
            WorkspaceInvitationKeyOptionsValidator>();

        services.AddOptions<WorkspaceInvitationKeyOptions>()
            .Bind(configuration.GetSection(
                WorkspaceInvitationKeyOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<WorkspaceInvitationKeyProviderFactory>();

        services.AddSingleton<WorkspaceInvitationKeyProvider>(
            provider =>
            {
                var keys = provider.GetRequiredService<
                    IOptions<WorkspaceInvitationKeyOptions>>().Value;

                var delivery = provider.GetRequiredService<
                    IOptions<WorkspaceInvitationDeliveryOptions>>().Value;

                var environment =
                    provider.GetRequiredService<IHostEnvironment>();

                if (environment.IsEnvironment("Testing") &&
                    !delivery.Enabled &&
                    string.IsNullOrWhiteSpace(keys.KeyDirectory))
                {
                    return new WorkspaceInvitationKeyProvider(
                        new EphemeralDataProtectionProvider());
                }

                return provider.GetRequiredService<
                    WorkspaceInvitationKeyProviderFactory>()
                    .Create();
            });

        services.AddHostedService<
            WorkspaceInvitationKeyStartupValidator>();

        return services;
    }
}

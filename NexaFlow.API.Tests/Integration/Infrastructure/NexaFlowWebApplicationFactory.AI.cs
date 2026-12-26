using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    internal AiTestStreamingProvider? AiStreamingProvider { get; set; }

    private void ConfigureAiConversationTestDependencies(
        IServiceCollection services)
    {
        services.RemoveAll<IOptions<AiConversationOptions>>();

        services.AddSingleton<IOptions<AiConversationOptions>>(
            Microsoft.Extensions.Options.Options.Create(
                new AiConversationOptions
                {
                    Enabled = _enableAiConversations,
                    StreamingEnabled =
                        _enableAiStreaming ?? (AiStreamingProvider is not null),
                    BusinessContextEnabled = _enableAiBusinessContext
                }));

        if (!_enableAiConversations)
        {
            return;
        }

        var startupValidators = services
            .Where(item =>
                item.ServiceType == typeof(IHostedService) &&
                item.ImplementationType ==
                    typeof(AiConversationKeyStartupValidator))
            .ToArray();

        foreach (var descriptor in startupValidators)
        {
            services.Remove(descriptor);
        }

        if (AiStreamingProvider is not null)
        {
            var streamingProvider = AiStreamingProvider;

            services.RemoveAll<NexaFlow.API.Services.GroqService>();

            services.AddScoped<HttpClient>(_ =>
                new HttpClient(streamingProvider, disposeHandler: false));

            services.AddScoped(serviceProvider =>
                new NexaFlow.API.Services.GroqService(
                    serviceProvider.GetRequiredService<HttpClient>(),
                    new Microsoft.Extensions.Configuration.ConfigurationBuilder()
                        .AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["Groq:ApiKey"] = "integration-test-only",
                                ["Groq:Model"] = "integration-test-model"
                            })
                        .Build()));
        }

        var provider = new EphemeralDataProtectionProvider();

        services.RemoveAll<AiConversationContentProtector>();
        services.RemoveAll<AiConversationTitleProtector>();

        services.AddScoped(_ =>
            new AiConversationContentProtector(provider));

        services.AddScoped(_ =>
            new AiConversationTitleProtector(provider));
    }
}

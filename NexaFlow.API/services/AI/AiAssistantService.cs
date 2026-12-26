using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;
using System.Runtime.CompilerServices;

namespace NexaFlow.API.Services;

public class AiAssistantService
{
    private readonly AnalyticsService _analyticsService;
    private readonly GroqService _groqService;
    private readonly IOptions<AiConversationOptions>? _options;

    public AiAssistantService(
        AnalyticsService analyticsService,
        GroqService groqService,
        IOptions<AiConversationOptions>? options = null)
    {
        _analyticsService = analyticsService;
        _groqService = groqService;
        _options = options;
    }

    private bool IncludeBusinessContext(bool requested)
    {
        return AiBusinessContextPolicy.ShouldInclude(
            _options?.Value.BusinessContextEnabled == true,
            requested);
    }

    public async Task<AiChatResponseDto> AskAsync(
        string message,
        IReadOnlyList<ChatHistoryMessageDto> history,
        CancellationToken cancellationToken = default,
        bool includeBusinessContext = false)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string reply;
        AiProviderUsage? usage = null;

        if (IncludeBusinessContext(includeBusinessContext))
        {
            var overview =
                await _analyticsService.GetOverviewAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            reply = await _groqService.GenerateResponseAsync(
                message.Trim(),
                overview,
                history,
                cancellationToken, value => usage = value);
        }
        else
        {
            reply = await _groqService.GenerateGeneralResponseAsync(
                message.Trim(),
                history,
                cancellationToken, value => usage = value);
        }

        return new AiChatResponseDto
        {
            Reply = reply,
            ProviderModel = usage?.Model,
            PromptTokens = usage?.PromptTokens,
            CompletionTokens = usage?.CompletionTokens,
            Source = "NexaFlow AI - Groq",
            GeneratedAt = DateTime.UtcNow
        };
    }

    public async IAsyncEnumerable<AiProviderStreamEvent>
        AskStreamAsync(
            string message,
            IReadOnlyList<ChatHistoryMessageDto> history,
            [EnumeratorCancellation]
            CancellationToken cancellationToken = default,
            bool includeBusinessContext = false)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IAsyncEnumerable<AiProviderStreamEvent> events;

        if (IncludeBusinessContext(includeBusinessContext))
        {
            var overview =
                await _analyticsService.GetOverviewAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            events = _groqService.GenerateStreamAsync(
                message.Trim(),
                overview,
                history,
                cancellationToken);
        }
        else
        {
            events = _groqService.GenerateGeneralStreamAsync(
                message.Trim(),
                history,
                cancellationToken);
        }

        await foreach (var item in
            events.WithCancellation(cancellationToken))
        {
            yield return item;
        }
    }
}

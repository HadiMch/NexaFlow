
using System.Net.Http.Headers;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Services;

public class GroqService
{
    private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";
    private const string DefaultModel = "openai/gpt-oss-20b";
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public GroqService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<string> GenerateResponseAsync(
        string question,
        AnalyticsOverviewDto overview,
        IReadOnlyList<ChatHistoryMessageDto> history,
        CancellationToken cancellationToken = default,
        Action<AiProviderUsage>? onUsage = null)
    {
        return await GenerateMessagesAsync(
            GroqMessageBuilder.Build(question, overview, history),
            cancellationToken, onUsage);
    }

    public Task<string> GenerateGeneralResponseAsync(
        string question,
        IReadOnlyList<ChatHistoryMessageDto> history,
        CancellationToken cancellationToken = default,
        Action<AiProviderUsage>? onUsage = null)
    {
        return GenerateMessagesAsync(
            GroqMessageBuilder.BuildWithoutBusinessContext(
                question, history),
            cancellationToken, onUsage);
    }

    internal async Task<string> GenerateMessagesAsync(
        IReadOnlyList<GroqChatMessage> messages,
        CancellationToken cancellationToken = default,
        Action<AiProviderUsage>? onUsage = null)
    {
        var apiKey = _configuration["Groq:ApiKey"];
        var model = _configuration["Groq:Model"] ?? DefaultModel;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Groq API key is not configured.");
        }

        var payload = new
        {
            model,
            messages,
            max_completion_tokens = 1200
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        request.Content = JsonContent.Create(
            payload,
            options: new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            }
        );

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Groq API request failed with HTTP " +
                $"{(int)response.StatusCode}.",
                null,
                response.StatusCode
            );
        }
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await GroqResponseParser.ParseAsync(stream, cancellationToken, onUsage);
    }

    public IAsyncEnumerable<AiProviderStreamEvent>
        GenerateStreamAsync(
            string question,
            AnalyticsOverviewDto overview,
            IReadOnlyList<ChatHistoryMessageDto> history,
            CancellationToken cancellationToken = default)
    {
        return StreamMessagesAsync(
            GroqMessageBuilder.Build(question, overview, history),
            cancellationToken);
    }

    internal async IAsyncEnumerable<AiProviderStreamEvent>
        StreamMessagesAsync(
            IReadOnlyList<GroqChatMessage> messages,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
            CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["Groq:ApiKey"];
        var model = _configuration["Groq:Model"] ?? DefaultModel;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Groq API key is not configured.");
        }

        var payload = new
        {
            model,
            messages,
            max_completion_tokens = 1200,
            stream = true
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post, Endpoint);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue(
                "text/event-stream"));

        request.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Groq API request failed with HTTP {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        if (!string.Equals(
                response.Content.Headers.ContentType?.MediaType,
                "text/event-stream",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new AiProviderStreamException(
                "The AI provider returned an unexpected content type.");
        }

        await using var stream =
            await response.Content.ReadAsStreamAsync(
                cancellationToken);

        await foreach (var item in
            GroqStreamingResponseReader.ReadAsync(
                stream, cancellationToken))
        {
            yield return item;
        }
    }


    public IAsyncEnumerable<AiProviderStreamEvent>
        GenerateGeneralStreamAsync(
            string question,
            IReadOnlyList<ChatHistoryMessageDto> history,
            CancellationToken cancellationToken = default)
    {
        return StreamMessagesAsync(
            GroqMessageBuilder.BuildWithoutBusinessContext(
                question, history),
            cancellationToken);
    }

}
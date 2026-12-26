using System.Text.Json;

namespace NexaFlow.API.Services.AI;

public static class GroqResponseParser
{
    public static async Task<string> ParseAsync(
        Stream responseStream,
        CancellationToken cancellationToken = default,
        Action<AiProviderUsage>? onUsage = null)
    {
        using var document =
            await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            throw new InvalidOperationException(
                "Groq returned no response choices.");
        }

        var firstChoice = choices[0];

        if (firstChoice.ValueKind != JsonValueKind.Object ||
            !firstChoice.TryGetProperty("message", out var message) ||
            message.ValueKind != JsonValueKind.Object ||
            !message.TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException(
                "Groq returned no message content.");
        }

        var answer = content.GetString();

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new InvalidOperationException(
                "Groq returned an empty response.");
        }

        string? model = null;

        if (root.TryGetProperty("model", out var modelValue) &&
            modelValue.ValueKind == JsonValueKind.String)
        {
            model = modelValue.GetString();

            if (model?.Length > 160)
            {
                model = null;
            }
        }

        int? promptTokens = null;
        int? completionTokens = null;

        if (root.TryGetProperty("usage", out var usage) &&
            usage.ValueKind == JsonValueKind.Object)
        {
            promptTokens = ReadTokenCount(
                usage, "prompt_tokens");

            completionTokens = ReadTokenCount(
                usage, "completion_tokens");
        }

        onUsage?.Invoke(new AiProviderUsage(
            model, promptTokens, completionTokens));

        return answer;
    }

    private static int? ReadTokenCount(
        JsonElement element,
        string property)
    {
        return element.TryGetProperty(property, out var value) &&
            value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out var count) &&
            count >= 0
                ? count
                : null;
    }
}
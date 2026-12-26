using System.Text.Json;

namespace NexaFlow.API.Services.AI;

internal sealed record GroqStreamChunk(
    string? Content,
    string? Model,
    string? FinishReason,
    int? PromptTokens,
    int? CompletionTokens,
    bool IsDone);

internal static class GroqStreamChunkParser
{
    internal static GroqStreamChunk Parse(string payload)
    {
        if (payload.Length >
            AiProviderStreamLimits.MaximumEventCharacters)
        {
            throw new AiProviderStreamException(
                "The AI provider returned an oversized event.");
        }

        if (payload == "[DONE]")
        {
            return new(null, null, null, null, null, true);
        }

        using var document = JsonDocument.Parse(payload);

        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object ||
            root.TryGetProperty("error", out _))
        {
            throw new AiProviderStreamException(
                "The AI provider returned an invalid stream event.");
        }

        var model = ReadString(
            root,
            "model",
            AiProviderStreamLimits.MaximumModelCharacters);

        string? content = null;
        string? finishReason = null;

        if (root.TryGetProperty("choices", out var choices))
        {
            if (choices.ValueKind != JsonValueKind.Array)
            {
                throw new AiProviderStreamException(
                    "The AI provider returned invalid choices.");
            }

            if (choices.GetArrayLength() > 0)
            {
                var choice = choices[0];

                if (choice.ValueKind != JsonValueKind.Object)
                {
                    throw new AiProviderStreamException(
                        "The AI provider returned an invalid choice.");
                }

                finishReason = ReadString(
                    choice,
                    "finish_reason",
                    AiProviderStreamLimits
                        .MaximumFinishReasonCharacters);

                if (choice.TryGetProperty("delta", out var delta) &&
                    delta.ValueKind == JsonValueKind.Object)
                {
                    content = ReadString(
                        delta,
                        "content",
                        AiProviderStreamLimits
                            .MaximumResponseCharacters);
                }
            }
        }

        int? promptTokens = null;
        int? completionTokens = null;

        if (root.TryGetProperty("usage", out var usage) &&
            usage.ValueKind == JsonValueKind.Object)
        {
            promptTokens = ReadCount(usage, "prompt_tokens");
            completionTokens = ReadCount(
                usage, "completion_tokens");
        }

        return new(
            content,
            model,
            finishReason,
            promptTokens,
            completionTokens,
            false);
    }

    private static string? ReadString(
        JsonElement element,
        string property,
        int maximumLength)
    {
        if (!element.TryGetProperty(property, out var value) ||
            value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new AiProviderStreamException(
                "The AI provider returned invalid stream metadata.");
        }

        var result = value.GetString();

        if (result?.Length > maximumLength)
        {
            throw new AiProviderStreamException(
                "The AI provider exceeded a stream limit.");
        }

        return result;
    }

    private static int? ReadCount(
        JsonElement element,
        string property)
    {
        if (!element.TryGetProperty(property, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var count) ||
            count < 0)
        {
            return null;
        }

        return count;
    }
}

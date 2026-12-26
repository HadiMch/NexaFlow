using System.Runtime.CompilerServices;

namespace NexaFlow.API.Services.AI;

internal static class GroqStreamingResponseReader
{
    internal static async IAsyncEnumerable<AiProviderStreamEvent>
        ReadAsync(
            Stream stream,
            [EnumeratorCancellation]
            CancellationToken ct = default)
    {
        var totalCharacters = 0;

        string? model = null;
        string? finishReason = null;

        int? promptTokens = null;
        int? completionTokens = null;

        await foreach (var payload in
            AiServerSentEventReader.ReadAsync(stream, ct))
        {
            var chunk = GroqStreamChunkParser.Parse(payload);

            model = chunk.Model ?? model;
            finishReason = chunk.FinishReason ?? finishReason;
            promptTokens = chunk.PromptTokens ?? promptTokens;
            completionTokens =
                chunk.CompletionTokens ?? completionTokens;

            if (chunk.IsDone)
            {
                if (totalCharacters == 0)
                {
                    throw new AiProviderStreamException(
                        "The AI provider returned an empty response.");
                }

                if (finishReason is not ("stop" or "length"))
                {
                    throw new AiProviderStreamException(
                        "The AI provider did not complete the response normally.");
                }

                yield return new AiProviderStreamEvent(
                    AiProviderStreamEventType.Completed,
                    Model: model,
                    FinishReason: finishReason,
                    PromptTokens: promptTokens,
                    CompletionTokens: completionTokens);

                yield break;
            }

            if (string.IsNullOrEmpty(chunk.Content))
            {
                continue;
            }

            totalCharacters += chunk.Content.Length;

            if (totalCharacters >
                AiProviderStreamLimits.MaximumResponseCharacters)
            {
                throw new AiProviderStreamException(
                    "The AI response exceeded its permitted length.");
            }

            yield return new AiProviderStreamEvent(
                AiProviderStreamEventType.Content,
                Content: chunk.Content);
        }

        throw new AiProviderStreamException(
            "The AI provider disconnected before completing the response.");
    }
}

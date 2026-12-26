using System.Text;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqStreamingResponseReaderTests
{
    private static MemoryStream CreateStream(string text)
    {
        return new MemoryStream(
            Encoding.UTF8.GetBytes(text));
    }

    private static async Task<List<AiProviderStreamEvent>>
        CollectAsync(string text)
    {
        using var stream = CreateStream(text);

        var events = new List<AiProviderStreamEvent>();

        await foreach (var item in
            GroqStreamingResponseReader.ReadAsync(stream))
        {
            events.Add(item);
        }

        return events;
    }

    [Fact]
    public async Task ReadsContentDeltasAndCompletion()
    {
        const string input = """
            data: {"model":"test-model","choices":[{"delta":{"content":"Hello"}}]}

            data: {"choices":[{"delta":{"content":" world"}}]}

            data: {"choices":[{"delta":{},"finish_reason":"stop"}],"usage":{"prompt_tokens":10,"completion_tokens":2}}

            data: [DONE]

            """;

        var events = await CollectAsync(input + "\n");

        Assert.Equal(3, events.Count);

        Assert.Equal("Hello", events[0].Content);
        Assert.Equal(" world", events[1].Content);

        var completed = events[2];

        Assert.Equal(
            AiProviderStreamEventType.Completed,
            completed.Type);

        Assert.Equal("test-model", completed.Model);
        Assert.Equal("stop", completed.FinishReason);
        Assert.Equal(10, completed.PromptTokens);
        Assert.Equal(2, completed.CompletionTokens);
    }

    [Fact]
    public async Task IgnoresReasoningAndRoleMetadata()
    {
        const string input = """
            data: {"choices":[{"delta":{"role":"assistant","reasoning":"internal content"}}]}

            data: {"choices":[{"delta":{"content":"Visible answer"}}]}

            data: {"choices":[{"delta":{},"finish_reason":"stop"}]}

            data: [DONE]

            """;

        var events = await CollectAsync(input + "\n");

        Assert.Equal(2, events.Count);
        Assert.Equal("Visible answer", events[0].Content);
    }

    [Fact]
    public async Task RejectsTruncatedResponse()
    {
        const string input = """
            data: {"choices":[{"delta":{"content":"Incomplete"}}]}

            """;

        await Assert.ThrowsAsync<AiProviderStreamException>(
            () => CollectAsync(input + "\n"));
    }

    [Fact]
    public async Task RejectsEmptyResponse()
    {
        await Assert.ThrowsAsync<AiProviderStreamException>(
            () => CollectAsync("data: [DONE]\n\n"));
    }

    [Fact]
    public async Task RejectsProviderErrorEvent()
    {
        const string input =
            "data: {\"error\":{\"message\":\"Provider error\"}}\n\n";

        await Assert.ThrowsAsync<AiProviderStreamException>(
            () => CollectAsync(input));
    }

    [Fact]
    public async Task SupportsCrLfEventSeparators()
    {
        const string input =
            "data: {\"choices\":[{\"delta\":{\"content\":\"Hello\"},\"finish_reason\":\"stop\"}]}\r\n\r\n" +
            "data: [DONE]\r\n\r\n";

        var events = await CollectAsync(input);

        Assert.Equal(2, events.Count);
        Assert.Equal("Hello", events[0].Content);
    }

    [Fact]
    public async Task HonorsCancellation()
    {
        using var stream = CreateStream(
            "data: [DONE]\n\n");

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await foreach (var item in
                    GroqStreamingResponseReader.ReadAsync(
                        stream, cancellation.Token))
                {
                    _ = item;
                }
            });
    }

    [Fact]
    public async Task RejectsOversizedEvents()
    {
        var input = "data: " +
            new string('x', 262145) + "\n\n";

        await Assert.ThrowsAsync<AiProviderStreamException>(
            () => CollectAsync(input));
    }

    [Fact]
    public async Task RejectsAbnormalFinishReason()
    {
        const string input =
            "data: {\"choices\":[{\"delta\":{\"content\":\"Partial\"},\"finish_reason\":\"content_filter\"}]}\n\n" +
            "data: [DONE]\n\n";

        await Assert.ThrowsAsync<AiProviderStreamException>(
            () => CollectAsync(input));
    }
}

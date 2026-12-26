using System.Text;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiProviderUsageParserTests
{
    [Fact]
    public async Task ReadsActualProviderTokenCounts()
    {
        const string json = """
        {
          "model": "test-model",
          "choices": [
            {"message": {"content": "Test response"}}
          ],
          "usage": {
            "prompt_tokens": 120,
            "completion_tokens": 80
          }
        }
        """;

        using var stream =
            new MemoryStream(Encoding.UTF8.GetBytes(json));

        AiProviderUsage? usage = null;

        var reply = await GroqResponseParser.ParseAsync(
            stream,
            onUsage: value => usage = value);

        Assert.Equal("Test response", reply);
        Assert.NotNull(usage);
        Assert.Equal("test-model", usage.Model);
        Assert.Equal(120, usage.PromptTokens);
        Assert.Equal(80, usage.CompletionTokens);
    }

    [Fact]
    public async Task MissingUsageIsNotRecordedAsZero()
    {
        const string json = """
        {
          "choices": [
            {"message": {"content": "Test response"}}
          ]
        }
        """;

        using var stream =
            new MemoryStream(Encoding.UTF8.GetBytes(json));

        AiProviderUsage? usage = null;

        await GroqResponseParser.ParseAsync(
            stream,
            onUsage: value => usage = value);

        Assert.NotNull(usage);
        Assert.Null(usage.PromptTokens);
        Assert.Null(usage.CompletionTokens);
    }

    [Fact]
    public async Task InvalidTokenCountsRemainUnknown()
    {
        const string json = """
        {
          "choices": [
            {"message": {"content": "Test response"}}
          ],
          "usage": {
            "prompt_tokens": -1,
            "completion_tokens": "invalid"
          }
        }
        """;

        using var stream =
            new MemoryStream(Encoding.UTF8.GetBytes(json));

        AiProviderUsage? usage = null;

        await GroqResponseParser.ParseAsync(
            stream,
            onUsage: value => usage = value);

        Assert.NotNull(usage);
        Assert.Null(usage.PromptTokens);
        Assert.Null(usage.CompletionTokens);
    }
}

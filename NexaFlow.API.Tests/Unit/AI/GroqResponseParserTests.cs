using System.Text;
using System.Text.Json;
using NexaFlow.API.Services.AI;
using Xunit;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqResponseParserTests
{
    private static async Task<string> ParseAsync(string json)
    {
        using var stream = new MemoryStream(
            Encoding.UTF8.GetBytes(json));

        return await GroqResponseParser.ParseAsync(stream);
    }

    [Fact]
    public async Task ValidResponse_ReturnsAssistantContent()
    {
        var result = await ParseAsync(
            """{"choices":[{"message":{"content":"Hello from Groq"}}]}""");

        Assert.Equal("Hello from Groq", result);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"choices":[]}""")]
    [InlineData("""{"choices":[{}]}""")]
    [InlineData("""{"choices":[{"message":{}}]}""")]
    [InlineData("""{"choices":[{"message":{"content":null}}]}""")]
    [InlineData("""{"choices":[{"message":{"content":"   "}}]}""")]
    [InlineData("""{"choices":[null]}""")]
    public async Task InvalidResponse_ThrowsInvalidOperation(
        string json)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ParseAsync(json));
    }

    [Fact]
    public async Task MalformedJson_ThrowsJsonException()
    {
        await Assert.ThrowsAnyAsync<JsonException>(
            () => ParseAsync("{invalid json"));
    }
}
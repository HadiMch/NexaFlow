using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingHttpLifecycleTests
{
    private const string BasePath =
        "/api/ai-assistant/conversations";

    private static async Task<Guid> CreateConversationAsync(
        AiConversationSessionFixture fixture)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, BasePath);

        request.Headers.Add(
            "X-CSRF-TOKEN",
            await fixture.GetCsrfAsync());

        using var response =
            await fixture.Client.SendAsync(request);

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("id").GetGuid();
    }

    private static async Task<List<JsonElement>> StreamAsync(
        AiConversationSessionFixture fixture,
        Guid conversationId,
        Guid requestId,
        string question = "Explain project management.")
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{BasePath}/{conversationId}/messages/stream");

        request.Headers.Add(
            "X-CSRF-TOKEN",
            await fixture.GetCsrfAsync());

        request.Content = JsonContent.Create(new
        {
            message = question,
            requestId,
            includeBusinessContext = false
        });

        using var response = await fixture.Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            "application/x-ndjson",
            response.Content.Headers.ContentType?.MediaType);

        Assert.True(
            response.Headers.CacheControl?.NoStore);

        using var reader = new StreamReader(
            await response.Content.ReadAsStreamAsync());

        var events = new List<JsonElement>();

        while (await reader.ReadLineAsync() is string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            using var document = JsonDocument.Parse(line);
            events.Add(document.RootElement.Clone());
        }

        return events;
    }

    [Fact]
    public async Task AuthenticatedRequest_StreamsAndPersistsTurn()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        var id = await CreateConversationAsync(fixture);
        var requestId = Guid.NewGuid();

        var events = await StreamAsync(
            fixture, id, requestId);

        Assert.Equal(2, events.Count);

        Assert.Equal(
            "delta",
            events[0].GetProperty("type").GetString());

        Assert.Equal(
            provider.ResponseText,
            events[0].GetProperty("content").GetString());

        Assert.Equal(
            "completed",
            events[1].GetProperty("type").GetString());

        var turn = events[1].GetProperty("turn");

        Assert.Equal(
            id,
            turn.GetProperty("conversationId").GetGuid());

        Assert.Equal(
            provider.ResponseText,
            turn.GetProperty("assistantMessage")
                .GetProperty("content").GetString());

        Assert.Equal(1, provider.RequestCount);

        var messages = await fixture.Authentication.Db
            .AiConversationMessages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == id &&
                message.RequestId == requestId)
            .ToListAsync();

        Assert.Equal(2, messages.Count);

        Assert.All(messages, message =>
            Assert.Equal(false, message.BusinessContextRequested));

        Assert.All(messages, message =>
            Assert.NotEqual(provider.ResponseText, message.Content));
    }

    [Fact]
    public async Task CompletedRequest_ReplaysWithoutProviderCall()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        var id = await CreateConversationAsync(fixture);
        var requestId = Guid.NewGuid();

        var first = await StreamAsync(
            fixture, id, requestId);

        var replay = await StreamAsync(
            fixture, id, requestId);

        Assert.Single(replay);

        Assert.Equal(
            "completed",
            replay[0].GetProperty("type").GetString());

        Assert.Equal(
            first[^1].GetProperty("turn")
                .GetProperty("assistantMessage")
                .GetProperty("id").GetGuid(),

            replay[0].GetProperty("turn")
                .GetProperty("assistantMessage")
                .GetProperty("id").GetGuid());

        Assert.Equal(1, provider.RequestCount);
    }

    [Fact]
    public async Task ReusedRequestId_WithChangedQuestion_IsRejected()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        var id = await CreateConversationAsync(fixture);
        var requestId = Guid.NewGuid();

        await StreamAsync(fixture, id, requestId);

        var events = await StreamAsync(
            fixture, id, requestId,
            "A completely different question.");

        Assert.Single(events);

        Assert.Equal(
            "error",
            events[0].GetProperty("type").GetString());

        Assert.Equal(1, provider.RequestCount);
    }

    [Fact]
    public async Task TruncatedResponse_IsNotPersisted()
    {
        using var provider = new AiTestStreamingProvider
        {
            FinishReason = "length"
        };

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        var id = await CreateConversationAsync(fixture);
        var requestId = Guid.NewGuid();

        var events = await StreamAsync(
            fixture, id, requestId);

        Assert.Equal(
            "error",
            events[^1].GetProperty("type").GetString());

        Assert.Equal(
            "output_limit",
            events[^1].GetProperty("code").GetString());

        Assert.False(await fixture.Authentication.Db
            .AiConversationMessages
            .AnyAsync(message =>
                message.ConversationId == id));

        Assert.False(await fixture.Authentication.Db
            .AiConversationGenerationClaims
            .AnyAsync(claim =>
                claim.ConversationId == id));
    }

    [Fact]
    public async Task MissingConversation_DoesNotContactProvider()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{BasePath}/{Guid.NewGuid()}/messages/stream");

        request.Headers.Add(
            "X-CSRF-TOKEN",
            await fixture.GetCsrfAsync());

        request.Content = JsonContent.Create(new
        {
            message = "Test question",
            requestId = Guid.NewGuid()
        });

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        Assert.Equal(0, provider.RequestCount);
    }
}

using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NexaFlow.API.Services;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqStreamingTransportTests
{
    private sealed class TestHandler(
        Func<HttpRequestMessage, CancellationToken,
            Task<HttpResponseMessage>> response)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return response(request, cancellationToken);
        }
    }

    private static GroqService CreateService(HttpClient client)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Groq:ApiKey"] = "isolated-test-key",
                    ["Groq:Model"] = "test-model"
                })
            .Build();

        return new GroqService(client, configuration);
    }

    private static List<GroqChatMessage> Messages() =>
    [
        new("user", "Test question")
    ];

    [Fact]
    public async Task SendsActualStreamingRequest()
    {
        using var handler = new TestHandler(
            async (request, ct) =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);

                Assert.Equal(
                    "https://api.groq.com/openai/v1/chat/completions",
                    request.RequestUri?.AbsoluteUri);

                Assert.Equal(
                    "Bearer",
                    request.Headers.Authorization?.Scheme);

                Assert.Contains(
                    request.Headers.Accept,
                    item => item.MediaType == "text/event-stream");

                Assert.NotNull(request.Content);

                using var payload = JsonDocument.Parse(
                    await request.Content.ReadAsStringAsync(ct));

                Assert.True(
                    payload.RootElement
                        .GetProperty("stream").GetBoolean());

                Assert.Equal(
                    "test-model",
                    payload.RootElement
                        .GetProperty("model").GetString());

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "data: {\"model\":\"test-model\",\"choices\":[{\"delta\":{\"content\":\"Hello\"},\"finish_reason\":\"stop\"}]}\n\n" +
                        "data: [DONE]\n\n",
                        Encoding.UTF8,
                        "text/event-stream")
                };
            });

        using var client = new HttpClient(handler);
        var service = CreateService(client);

        var events = new List<AiProviderStreamEvent>();

        await foreach (var item in
            service.StreamMessagesAsync(Messages()))
        {
            events.Add(item);
        }

        Assert.Equal(2, events.Count);
        Assert.Equal("Hello", events[0].Content);

        Assert.Equal(
            AiProviderStreamEventType.Completed,
            events[1].Type);
    }

    [Fact]
    public async Task PreservesProviderRateLimitStatus()
    {
        using var handler = new TestHandler(
            (_, _) => Task.FromResult(
                new HttpResponseMessage(
                    HttpStatusCode.TooManyRequests)));

        using var client = new HttpClient(handler);
        var service = CreateService(client);

        var exception =
            await Assert.ThrowsAsync<HttpRequestException>(
                async () =>
                {
                    await foreach (var item in
                        service.StreamMessagesAsync(Messages()))
                    {
                        _ = item;
                    }
                });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            exception.StatusCode);
    }

    [Fact]
    public async Task RejectsUnexpectedContentType()
    {
        using var handler = new TestHandler(
            (_, _) => Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "{}",
                        Encoding.UTF8,
                        "application/json")
                }));

        using var client = new HttpClient(handler);
        var service = CreateService(client);

        await Assert.ThrowsAsync<AiProviderStreamException>(
            async () =>
            {
                await foreach (var item in
                    service.StreamMessagesAsync(Messages()))
                {
                    _ = item;
                }
            });
    }

    [Fact]
    public async Task CancelsProviderRequest()
    {
        using var handler = new TestHandler(
            async (_, ct) =>
            {
                await Task.Delay(
                    Timeout.InfiniteTimeSpan, ct);

                return new HttpResponseMessage(
                    HttpStatusCode.OK);
            });

        using var client = new HttpClient(handler);
        var service = CreateService(client);

        using var cancellation =
            new CancellationTokenSource(
                TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await foreach (var item in
                    service.StreamMessagesAsync(
                        Messages(), cancellation.Token))
                {
                    _ = item;
                }
            });
    }
}

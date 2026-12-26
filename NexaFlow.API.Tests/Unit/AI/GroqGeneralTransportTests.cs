using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Services;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqGeneralTransportTests
{
    private sealed class Handler(
        Func<HttpRequestMessage, CancellationToken,
            Task<HttpResponseMessage>> execute)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct)
        {
            return execute(request, ct);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GeneralMode_DoesNotSendAutomaticStatistics(
        bool streaming)
    {
        using var handler = new Handler(
            async (request, ct) =>
            {
                Assert.NotNull(request.Content);

                using var document = JsonDocument.Parse(
                    await request.Content.ReadAsStringAsync(ct));

                var messages = document.RootElement
                    .GetProperty("messages");

                Assert.Equal(3, messages.GetArrayLength());

                var systemContext = messages[1]
                    .GetProperty("content")
                    .GetString();

                Assert.NotNull(systemContext);

                Assert.Contains(
                    "No current workspace statistics",
                    systemContext);

                Assert.DoesNotContain(
                    "Current NexaFlow aggregate business statistics:",
                    systemContext);

                var response = streaming
                    ? "data: {\"choices\":[{\"delta\":{\"content\":\"Hello\"},\"finish_reason\":\"stop\"}]}\n\n" +
                      "data: [DONE]\n\n"
                    : "{\"choices\":[{\"message\":{\"content\":\"Hello\"}}]}";

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        response,
                        Encoding.UTF8,
                        streaming
                            ? "text/event-stream"
                            : "application/json")
                };
            });

        using var client = new HttpClient(handler);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Groq:ApiKey"] = "isolated-test-key",
                    ["Groq:Model"] = "test-model"
                })
            .Build();

        var service = new GroqService(
            client, configuration);

        var history = Array.Empty<ChatHistoryMessageDto>();

        if (streaming)
        {
            var events = new List<
                NexaFlow.API.Services.AI.AiProviderStreamEvent>();

            await foreach (var item in
                service.GenerateGeneralStreamAsync(
                    "Explain project management.",
                    history))
            {
                events.Add(item);
            }

            Assert.Equal(2, events.Count);
            Assert.Equal("Hello", events[0].Content);
        }
        else
        {
            var reply =
                await service.GenerateGeneralResponseAsync(
                    "Explain project management.",
                    history);

            Assert.Equal("Hello", reply);
        }
    }
}

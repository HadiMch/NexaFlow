using System.Net;
using System.Text;
using System.Text.Json;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AiTestStreamingProvider : HttpMessageHandler
{
    private int requestCount;

    public int RequestCount =>
        Volatile.Read(ref requestCount);

    public string ResponseText { get; set; } =
        "Verified streaming response.";

    public bool PauseBeforeCompletion { get; set; }

    internal AiControlledResponseStream? ControlledStream
    {
        get;
        private set;
    }

    public string FinishReason { get; set; } = "stop";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken ct)
    {
        Interlocked.Increment(ref requestCount);

        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.NotNull(request.Content);

        using var payload = JsonDocument.Parse(
            await request.Content.ReadAsStringAsync(ct));

        Assert.True(
            payload.RootElement.GetProperty("stream").GetBoolean());

        var first = JsonSerializer.Serialize(new
        {
            model = "integration-test-model",
            choices = new[]
            {
                new
                {
                    delta = new
                    {
                        content = ResponseText
                    }
                }
            }
        });

        var final = JsonSerializer.Serialize(new
        {
            model = "integration-test-model",
            choices = new[]
            {
                new
                {
                    delta = new { },
                    finish_reason = FinishReason
                }
            }
        });

        if (PauseBeforeCompletion)
        {
            ControlledStream = new AiControlledResponseStream(
                $"data: {first}\n\n",
                $"data: {final}\n\n" +
                "data: [DONE]\n\n");

            var streamContent =
                new StreamContent(ControlledStream);

            streamContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue(
                    "text/event-stream");

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = streamContent
            };
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $"data: {first}\n\n" +
                $"data: {final}\n\n" +
                "data: [DONE]\n\n",
                Encoding.UTF8,
                "text/event-stream")
        };
    }
}

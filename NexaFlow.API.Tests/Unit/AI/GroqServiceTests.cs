using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services;
using Xunit;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqServiceTests
{
    private const string TestApiKey =
        "test-groq-key-do-not-use";

    private static IConfiguration CreateConfiguration(
        bool includeKey = true)
    {
        var values = new Dictionary<string, string?>();

        if (includeKey)
            values["Groq:ApiKey"] = TestApiKey;

        values["Groq:Model"] = "test-model";

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static AnalyticsOverviewDto CreateOverview() => new()
    {
        TotalCustomers = 12,
        TotalProducts = 5,
        TotalTasks = 3
    };

    private sealed class StubHandler(
        Func<HttpRequestMessage,
            CancellationToken,
            Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return responder(request, cancellationToken);
        }
    }

    [Fact]
    public async Task Request_SendsOnlyExpectedDataAndKeepsKeyOutOfBody()
    {
        var calls = 0;

        using var handler = new StubHandler(async (request, ct) =>
        {
            calls++;

            Assert.Equal(HttpMethod.Post, request.Method);

            Assert.Equal(
                "https://api.groq.com/openai/v1/chat/completions",
                request.RequestUri?.ToString());

            Assert.Equal(
                "Bearer",
                request.Headers.Authorization?.Scheme);

            Assert.Equal(
                TestApiKey,
                request.Headers.Authorization?.Parameter);

            Assert.NotNull(request.Content);

            var body = await request.Content.ReadAsStringAsync(ct);

            Assert.DoesNotContain(TestApiKey, body);

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;

            Assert.Equal("test-model",
                root.GetProperty("model").GetString());

            Assert.Equal(1200,
                root.GetProperty("max_completion_tokens").GetInt32());

            var messages = root.GetProperty("messages");

            Assert.Equal(5, messages.GetArrayLength());

            Assert.Equal("system",
                messages[0].GetProperty("role").GetString());

            Assert.Equal("system",
                messages[1].GetProperty("role").GetString());

            Assert.Equal("user",
                messages[2].GetProperty("role").GetString());

            Assert.Equal("assistant",
                messages[3].GetProperty("role").GetString());

            Assert.Equal("user",
                messages[4].GetProperty("role").GetString());

            var statistics =
                messages[1].GetProperty("content").GetString()!;

            Assert.Contains("\"TotalCustomers\":12", statistics);
            Assert.Contains("\"TotalProducts\":5", statistics);

            Assert.Equal(
                "Previous question",
                messages[2].GetProperty("content").GetString());

            Assert.Equal(
                "Prior answer",
                messages[3].GetProperty("content").GetString());

            Assert.Equal(
                "Current question",
                messages[4].GetProperty("content").GetString());
           
           
            // The final current question is checked separately below.
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"choices":[{"message":{"content":"Secure reply"}}]}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        using var client = new HttpClient(handler);

        var service = new GroqService(
            client,
            CreateConfiguration());

        var result = await service.GenerateResponseAsync(
            "Current question",
            CreateOverview(),
            new List<ChatHistoryMessageDto>
            {
                new()
                {
                    Role = "user",
                    Content = "Previous question"
                },
                new()
                {
                    Role = "assistant",
                    Content = "Prior answer"
                }
            });

        Assert.Equal("Secure reply", result);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task MissingApiKey_PreventsHttpRequest()
    {
        var calls = 0;

        using var handler = new StubHandler((_, _) =>
        {
            calls++;

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK));
        });

        using var client = new HttpClient(handler);

        var service = new GroqService(
            client,
            CreateConfiguration(includeKey: false));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GenerateResponseAsync(
                "Hello",
                CreateOverview(),
                Array.Empty<ChatHistoryMessageDto>()));

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task ProviderRateLimit_PreservesHttpStatus()
    {
        using var handler = new StubHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(
                HttpStatusCode.TooManyRequests)));

        using var client = new HttpClient(handler);

        var service = new GroqService(
            client,
            CreateConfiguration());

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GenerateResponseAsync(
                "Hello",
                CreateOverview(),
                Array.Empty<ChatHistoryMessageDto>()));

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            exception.StatusCode);
    }
}
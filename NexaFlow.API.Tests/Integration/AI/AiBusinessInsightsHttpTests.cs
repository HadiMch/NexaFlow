using System.Net;
using System.Text.Json;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiBusinessInsightsHttpTests
{
    private const string Path =
        "/api/ai-assistant/conversations/business-insights";

    [Fact]
    public async Task AuthorizedWorkspace_ReturnsVerifiedInsights()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        using var response =
            await fixture.Client.GetAsync(Path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = document.RootElement;

        Assert.Equal(
            "NexaFlow workspace analytics",
            result.GetProperty("source").GetString());

        Assert.Equal(
            3,
            result.GetProperty("charts").GetArrayLength());

        Assert.True(
            result.GetProperty("metrics").GetArrayLength() >= 7);

        Assert.True(response.Headers.CacheControl?.NoStore);

        Assert.Equal(0, provider.RequestCount);
    }

    [Fact]
    public async Task UnavailableWorkspace_DoesNotReturnInsights()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        fixture.Authentication.SelectWorkspace(Guid.NewGuid());

        using var response =
            await fixture.Client.GetAsync(Path);

        Assert.False(response.IsSuccessStatusCode);

        Assert.Equal(0, provider.RequestCount);
    }
}

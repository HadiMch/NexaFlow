using System.Net;
using System.Text.Json;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationHttpSecurityTests
{
    private const string Endpoint =
        "/api/ai-assistant/conversations";

    [Theory]
    [InlineData("")]
    [InlineData("/capabilities")]
    [InlineData("/00000000-0000-0000-0000-000000000001")]
    public async Task AnonymousRequest_IsUnauthorized(
        string suffix)
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            Endpoint + suffix);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task DisabledFeature_ReturnsUnavailable()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public async Task Capabilities_ReflectAllFeatureCombinations(
        bool enabled,
        bool streamingEnabled,
        bool businessContextEnabled)
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync(
                enableHttp: enabled,
                streamingEnabled: streamingEnabled,
                businessContextEnabled: businessContextEnabled);

        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(
            Endpoint + "/capabilities");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var capabilities = json.RootElement;

        Assert.Equal(
            enabled,
            capabilities.GetProperty("persistentConversations").GetBoolean());

        Assert.Equal(
            enabled && streamingEnabled,
            capabilities.GetProperty("streaming").GetBoolean());

        Assert.Equal(
            enabled && businessContextEnabled,
            capabilities.GetProperty("businessContext").GetBoolean());

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task MissingWorkspace_ReturnsBadRequest()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync(true);

        using var client = fixture.CreateClient();

        client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task ForeignWorkspace_ReturnsForbidden()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync(true);

        using var client = fixture.CreateClient();

        client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            Guid.NewGuid().ToString());

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}

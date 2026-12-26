using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingHttpSecurityTests
{
    [Fact]
    public async Task MissingCsrfToken_IsRejectedBeforeGeneration()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        using var response = await fixture.Client.PostAsJsonAsync(
            $"/api/ai-assistant/conversations/{Guid.NewGuid()}/messages/stream",
            new
            {
                message = "Test question",
                requestId = Guid.NewGuid()
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(0, provider.RequestCount);
    }

    [Fact]
    public async Task InvalidCsrfToken_IsRejectedBeforeGeneration()
    {
        using var provider = new AiTestStreamingProvider();

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/ai-assistant/conversations/{Guid.NewGuid()}/messages/stream");

        request.Headers.Add(
            "X-CSRF-TOKEN", "invalid-token");

        request.Content = JsonContent.Create(new
        {
            message = "Test question",
            requestId = Guid.NewGuid()
        });

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(0, provider.RequestCount);
    }
}

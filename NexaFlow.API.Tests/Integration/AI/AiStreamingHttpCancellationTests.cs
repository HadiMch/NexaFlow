using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingHttpCancellationTests
{
    [Fact]
    public async Task ClientDisconnection_CancelsActiveGeneration()
    {
        using var provider = new AiTestStreamingProvider
        {
            PauseBeforeCompletion = true
        };

        await using var fixture =
            await AiConversationSessionFixture.CreateAsync(provider);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var ct = timeout.Token;

        const string path =
            "/api/ai-assistant/conversations";

        using var create = new HttpRequestMessage(
            HttpMethod.Post, path);

        create.Headers.Add(
            "X-CSRF-TOKEN",
            await fixture.GetCsrfAsync());

        using var created =
            await fixture.Client.SendAsync(create, ct);

        created.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await created.Content.ReadAsStringAsync(ct));

        var id = document.RootElement
            .GetProperty("id").GetGuid();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{path}/{id}/messages/stream");

        request.Headers.Add(
            "X-CSRF-TOKEN",
            await fixture.GetCsrfAsync());

        request.Content = JsonContent.Create(new
        {
            message = "Explain project management.",
            requestId = Guid.NewGuid()
        });

        using var response = await fixture.Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            ct);

        response.EnsureSuccessStatusCode();

        using var reader = new StreamReader(
            await response.Content.ReadAsStreamAsync(ct));

        var line = await reader.ReadLineAsync(ct);

        Assert.NotNull(line);

        using var first = JsonDocument.Parse(line);

        Assert.Equal(
            "delta",
            first.RootElement.GetProperty("type").GetString());

        Assert.NotNull(provider.ControlledStream);

        await provider.ControlledStream.Waiting.WaitAsync(ct);

        response.Dispose();

        await provider.ControlledStream.Cancelled
            .WaitAsync(TimeSpan.FromSeconds(10), ct);

        while (await fixture.Authentication.Db
            .AiConversationGenerationClaims
            .AnyAsync(claim =>
                claim.ConversationId == id, ct))
        {
            await Task.Delay(100, ct);
        }

        Assert.False(await fixture.Authentication.Db
            .AiConversationMessages
            .AnyAsync(message =>
                message.ConversationId == id, ct));

        Assert.Equal(1, provider.RequestCount);
    }
}

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingHttpInterruptionTests
{
    private const string BasePath =
        "/api/ai-assistant/conversations";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActiveStream_RespectsSessionRevocation(
        bool revokeSession)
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

        using var create = new HttpRequestMessage(
            HttpMethod.Post, BasePath);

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
            $"{BasePath}/{id}/messages/stream");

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

        var firstLine = await reader.ReadLineAsync(ct);

        Assert.NotNull(firstLine);

        using var first = JsonDocument.Parse(firstLine);

        Assert.Equal(
            "delta",
            first.RootElement.GetProperty("type").GetString());

        Assert.NotNull(provider.ControlledStream);

        await provider.ControlledStream.Waiting.WaitAsync(ct);

        try
        {
            if (revokeSession)
            {
                var affected = await fixture.Authentication.Db
                    .AccountSessions
                    .Where(session =>
                        session.UserId == fixture.User.Id &&
                        session.RevokedAt == null)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(
                            session => session.RevokedAt,
                            (DateTime?)DateTime.UtcNow)
                        .SetProperty(
                            session => session.RevocationReason,
                            "TestRevocation"),
                        ct);

                Assert.Equal(1, affected);
            }
        }
        finally
        {
            if (!revokeSession)
            {
                provider.ControlledStream.Release();
            }
        }

        if (revokeSession)
        {
            await provider.ControlledStream.Cancelled
                .WaitAsync(TimeSpan.FromSeconds(10), ct);
        }

        var finalLine = await reader.ReadLineAsync(ct);

        Assert.NotNull(finalLine);

        using var final = JsonDocument.Parse(finalLine);

        Assert.Equal(
            revokeSession ? "error" : "completed",
            final.RootElement.GetProperty("type").GetString());

        if (revokeSession)
        {
            Assert.Equal(
                "access_revoked",
                final.RootElement.GetProperty("code").GetString());
        }

        Assert.Null(await reader.ReadLineAsync(ct));

        var count = await fixture.Authentication.Db
            .AiConversationMessages
            .CountAsync(message =>
                message.ConversationId == id, ct);

        Assert.Equal(revokeSession ? 0 : 2, count);

        Assert.False(await fixture.Authentication.Db
            .AiConversationGenerationClaims
            .AnyAsync(claim =>
                claim.ConversationId == id, ct));
    }
}

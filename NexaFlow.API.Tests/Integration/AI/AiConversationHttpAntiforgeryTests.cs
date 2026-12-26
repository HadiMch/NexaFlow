using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationHttpAntiforgeryTests
{
    private const string Endpoint =
        "/api/ai-assistant/conversations";

    [Theory]
    [InlineData("POST", "")]
    [InlineData("PUT", "/title")]
    [InlineData("DELETE", "")]
    [InlineData("POST", "/messages")]
    public async Task MissingCsrfToken_RejectsMutation(
        string method,
        string suffix)
    {
        await using var fixture =
            await AiConversationSessionFixture.CreateAsync();

        var client = fixture.Client;

        var conversationId = Guid.NewGuid();

        var url = method == "POST" && suffix == ""
            ? Endpoint
            : $"{Endpoint}/{conversationId}{suffix}";

        using var request = new HttpRequestMessage(
            new HttpMethod(method), url);

        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new
            {
                title = "Renamed conversation"
            });
        }
        else if (suffix == "/messages")
        {
            request.Content = JsonContent.Create(new
            {
                message = "Analyze inventory",
                requestId = Guid.NewGuid()
            });
        }

        using var response =
            await client.SendAsync(request);

        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest,
            $"HTTP {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        Assert.False(await fixture.Authentication.Db.AiConversations
            .AnyAsync(item =>
                item.WorkspaceId ==
                    fixture.Workspace.Id));
    }
}

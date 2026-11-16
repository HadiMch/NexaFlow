
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Tasks;

namespace NexaFlow.API.Tests.Integration.Security;

public class AiWorkspaceAuthorizationTests
{
    private static readonly object ValidRequest = new
    {
        Message = "Show my business statistics",
        History = Array.Empty<object>()
    };

    [Fact]
    public async Task Chat_MissingWorkspace_ReturnsBadRequest()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/ai-assistant/chat",
            ValidRequest);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Chat_InvalidWorkspace_ReturnsBadRequest()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        fixture.Client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            "not-a-guid");

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/ai-assistant/chat",
            ValidRequest);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Chat_UnauthorizedWorkspace_ReturnsForbidden()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        owner.Client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        owner.Client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            outsider.WorkspaceId.ToString());

        using var response = await owner.Client.PostAsJsonAsync(
            "/api/ai-assistant/chat",
            ValidRequest);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}

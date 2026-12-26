using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceRestorationHttpTestHelper
{
    internal static async Task<HttpResponseMessage> RequestAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string? csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/workspaces/{workspaceId}/restore");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await fixture.Client.SendAsync(request);
    }

    internal static async Task MarkPendingAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string ownerId)
    {
        var service = new WorkspaceDeletionRequestService(
            fixture.Db,
            TimeProvider.System);

        var result = await service.RequestAsync(
            workspaceId,
            ownerId,
            CancellationToken.None);

        Assert.NotNull(result);
    }
}

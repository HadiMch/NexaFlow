using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceDeletionHttpTestHelper
{
    internal static Task<HttpResponseMessage> RequestAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string? csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/workspaces/{workspaceId}");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return fixture.Client.SendAsync(request);
    }
}

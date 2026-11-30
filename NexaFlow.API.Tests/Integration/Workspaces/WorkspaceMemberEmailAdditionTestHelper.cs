using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceMemberEmailAdditionTestHelper
{
    internal static async Task<HttpResponseMessage> PostEmailAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string email,
        string? csrf,
        string? requestedRole = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/workspaces/{workspaceId}/members/by-email");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        request.Content = JsonContent.Create(new
        {
            Email = email,
            Role = requestedRole
        });

        return await fixture.Client.SendAsync(request);
    }
}

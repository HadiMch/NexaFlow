using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferHttpTestHelper
{
    public static string WorkspaceRoute(Guid workspaceId)
    {
        return $"/api/workspaces/{workspaceId}/ownership-transfers";
    }

    public static string TransferRoute(Guid transferId)
    {
        return $"/api/workspace-ownership-transfers/{transferId}";
    }

    public static async Task<HttpResponseMessage> PostAsync(
        AuthenticationTestFixture fixture,
        string route,
        string? csrf,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, route);

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await fixture.Client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> IssueAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string recipientId,
        string? csrf,
        string password = AuthenticationTestFixture.Password)
    {
        return PostAsync(
            fixture,
            WorkspaceRoute(workspaceId),
            csrf,
            new
            {
                recipientUserId = recipientId,
                password
            });
    }
}

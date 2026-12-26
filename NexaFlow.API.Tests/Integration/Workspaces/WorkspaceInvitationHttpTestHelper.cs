using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceInvitationHttpTestHelper
{
    public static Task<HttpResponseMessage> IssueAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string email,
        string? csrf)
    {
        return SendAsync(
            fixture,
            HttpMethod.Post,
            $"/api/workspaces/{workspaceId}/invitations",
            csrf,
            new { Email = email });
    }

    public static Task<HttpResponseMessage> RespondAsync(
        AuthenticationTestFixture fixture,
        Guid invitationId,
        string token,
        bool? accept,
        string? csrf)
    {
        return SendAsync(
            fixture,
            HttpMethod.Post,
            $"/api/workspace-invitations/{invitationId}/respond",
            csrf,
            new { Token = token, Accept = accept });
    }

    public static Task<HttpResponseMessage> RevokeAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        Guid invitationId,
        string? csrf)
    {
        return SendAsync(
            fixture,
            HttpMethod.Delete,
            $"/api/workspaces/{workspaceId}/invitations/{invitationId}",
            csrf);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        AuthenticationTestFixture fixture,
        HttpMethod method,
        string endpoint,
        string? csrf,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            method, endpoint);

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
}

using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceMemberRemovalTestHelper
{
    internal static async Task<HttpResponseMessage> DeleteAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string targetUserId,
        string? csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/workspaces/{workspaceId}/members/{targetUserId}");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await fixture.Client.SendAsync(request);
    }

    internal static async Task<bool> MemberExistsAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId)
    {
        fixture.Db.ChangeTracker.Clear();

        return await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .AnyAsync(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId);
    }
}

using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceMemberAdditionTestHelper
{
    internal static async Task<HttpResponseMessage> PostAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string targetUserId,
        string? csrf,
        string? requestedRole = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/workspaces/{workspaceId}/members");

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        request.Content = JsonContent.Create(new
        {
            UserId = targetUserId,
            Role = requestedRole
        });

        return await fixture.Client.SendAsync(request);
    }

    internal static async Task<WorkspaceRole?> GetRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId)
    {
        fixture.Db.ChangeTracker.Clear();

        return await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId)
            .Select(m => (WorkspaceRole?)m.Role)
            .SingleOrDefaultAsync();
    }
}

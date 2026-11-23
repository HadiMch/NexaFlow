using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceMemberRoleTestHelper
{
    internal static async Task<string> LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return await fixture.GetCsrfAsync();
    }

    internal static async Task<HttpResponseMessage> PatchRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string targetUserId,
        string csrf,
        string role)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/workspaces/{workspaceId}/members/{targetUserId}/role");

        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { Role = role });

        return await fixture.Client.SendAsync(request);
    }

    internal static async Task SetOwnerAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId)
    {
        var updated = await fixture.Db.WorkspaceMemberships
            .Where(m => m.WorkspaceId == workspaceId &&
                        m.UserId == userId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    m => m.Role, WorkspaceRole.Owner));

        Assert.Equal(1, updated);
        fixture.Db.ChangeTracker.Clear();
    }
    internal static async Task AddMemberAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId,
        WorkspaceRole role)
    {
        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspaceId,
                UserId = userId,
                Role = role,
                CreatedAt = DateTime.UtcNow
            });

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();
    }

    internal static async Task<WorkspaceRole> ReadRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId)
    {
        fixture.Db.ChangeTracker.Clear();

        return await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId &&
                        m.UserId == userId)
            .Select(m => m.Role)
            .SingleAsync();
    }
}

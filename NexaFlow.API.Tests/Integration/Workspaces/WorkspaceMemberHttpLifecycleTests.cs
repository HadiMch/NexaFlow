using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberHttpLifecycleTests
{
    [Fact]
    public async Task RoleChanges_AffectExistingAuthenticatedCookie()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("lifecycle-owner");
        var user = await fixture.CreateUserAsync("lifecycle-user");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(
            fixture, workspace.Id, user.Id, WorkspaceRole.Admin);

        await LoginAsync(fixture, user.Email!);

        var endpoint = $"/api/workspaces/{workspace.Id}/members";

        using (var allowed = await fixture.Client.GetAsync(endpoint))
        {
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        await SetRoleAsync(fixture, workspace.Id, user.Id,
            WorkspaceRole.Member);

        using (var denied = await fixture.Client.GetAsync(endpoint))
        {
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }

        await SetRoleAsync(fixture, workspace.Id, user.Id,
            WorkspaceRole.Admin);

        using (var restored = await fixture.Client.GetAsync(endpoint))
        {
            Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        }
    }

    [Fact]
    public async Task MembershipRemoval_DoesNotTerminateOtherWorkspaceAccess()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("revoke-owner");
        var user = await fixture.CreateUserAsync("revoke-user");

        var first = await fixture.CreateWorkspaceAsync(owner);
        var second = await fixture.CreateWorkspaceAsync(user);

        await SetOwnerAsync(fixture, first.Id, owner.Id);
        await SetOwnerAsync(fixture, second.Id, user.Id);

        await AddMemberAsync(
            fixture, first.Id, user.Id, WorkspaceRole.Admin);

        await LoginAsync(fixture, user.Email!);

        var firstEndpoint = $"/api/workspaces/{first.Id}/members";
        var secondEndpoint = $"/api/workspaces/{second.Id}/members";

        using (var before = await fixture.Client.GetAsync(firstEndpoint))
        {
            Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        }

        var deleted = await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == first.Id &&
                m.UserId == user.Id)
            .ExecuteDeleteAsync();

        Assert.Equal(1, deleted);
        fixture.Db.ChangeTracker.Clear();

        using (var denied = await fixture.Client.GetAsync(firstEndpoint))
        {
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }

        using (var other = await fixture.Client.GetAsync(secondEndpoint))
        {
            Assert.Equal(HttpStatusCode.OK, other.StatusCode);
        }

        using (var session = await fixture.Client.GetAsync("/api/auth/me"))
        {
            Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        }
    }

    private static async Task SetRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId,
        WorkspaceRole role)
    {
        var updated = await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(m => m.Role, role));

        Assert.Equal(1, updated);
        fixture.Db.ChangeTracker.Clear();
    }
}

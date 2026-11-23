using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberRoleSecurityTests
{
    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member)]
    public async Task NonOwner_CannotChangeMemberRole(
        WorkspaceRole actorRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-root");
        var actor = await fixture.CreateUserAsync("role-actor");
        var target = await fixture.CreateUserAsync("role-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, actor.Id, actorRole);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Member);

        var csrf = await LoginAsync(fixture, actor.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, target.Id, csrf, "Admin");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Member,
            await ReadRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task Owner_CannotChangeOwnRole()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-self");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, owner.Id, csrf, "Member");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Owner,
            await ReadRoleAsync(fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task Owner_CannotChangeAnotherOwner()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-owner-a");
        var other = await fixture.CreateUserAsync("role-owner-b");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, other.Id, WorkspaceRole.Owner);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, other.Id, csrf, "Member");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Owner,
            await ReadRoleAsync(fixture, workspace.Id, other.Id));
    }

    [Fact]
    public async Task Owner_CannotModifyAnotherWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-cross-a");
        var other = await fixture.CreateUserAsync("role-cross-b");

        var first = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, first.Id, owner.Id);
        var second = await fixture.CreateWorkspaceAsync(other);
        await SetOwnerAsync(fixture, second.Id, other.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, second.Id, other.Id, csrf, "Admin");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Owner,
            await ReadRoleAsync(fixture, second.Id, other.Id));

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("InvalidRole")]
    [InlineData("")]
    public async Task InvalidRole_IsRejected(string role)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-invalid-a");
        var target = await fixture.CreateUserAsync("role-invalid-b");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Member);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, target.Id, csrf, role);

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Member,
            await ReadRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task MissingTarget_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-missing");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, Guid.NewGuid().ToString(),
            csrf, "Admin");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RevokedOwner_CannotChangeRole()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-revoked-a");
        var target = await fixture.CreateUserAsync("role-revoked-b");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Member);

        var csrf = await LoginAsync(fixture, owner.Email!);

        await fixture.Db.WorkspaceMemberships
            .Where(m => m.WorkspaceId == workspace.Id &&
                        m.UserId == owner.Id)
            .ExecuteDeleteAsync();

        fixture.Db.ChangeTracker.Clear();

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, target.Id, csrf, "Admin");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Member,
            await ReadRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task AnonymousRoleUpdate_IsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.PatchAsJsonAsync(
            $"/api/workspaces/{Guid.NewGuid()}/members/user/role",
            new { Role = "Admin" });

        Assert.Equal(
            HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RoleUpdate_RequiresCsrf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-csrf-a");
        var target = await fixture.CreateUserAsync("role-csrf-b");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Member);

        await LoginAsync(fixture, owner.Email!);

        using var missing = await fixture.Client.PatchAsJsonAsync(
            $"/api/workspaces/{workspace.Id}/members/{target.Id}/role",
            new { Role = "Admin" });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        using var invalid = await PatchRoleAsync(
            fixture, workspace.Id, target.Id,
            "invalid-token", "Admin");

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        Assert.Equal(
            WorkspaceRole.Member,
            await ReadRoleAsync(fixture, workspace.Id, target.Id));
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRemovalTestHelper;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberRemovalSecurityTests
{
    [Theory]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member, WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Member, WorkspaceRole.Admin)]
    public async Task UnauthorizedRole_CannotRemoveTarget(
        WorkspaceRole actorRole, WorkspaceRole targetRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-root");
        var actor = await fixture.CreateUserAsync("remove-actor");
        var target = await fixture.CreateUserAsync("remove-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(fixture, workspace.Id, actor.Id, actorRole);
        await AddMemberAsync(fixture, workspace.Id, target.Id, targetRole);

        var csrf = await LoginAsync(fixture, actor.Email!);

        using var response = await DeleteAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await MemberExistsAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task Owner_CannotRemoveSelf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-self");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await DeleteAsync(
            fixture, workspace.Id, owner.Id, csrf);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(await MemberExistsAsync(fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task Admin_CannotRemoveWorkspaceOwner()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-owner");
        var admin = await fixture.CreateUserAsync("remove-admin");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, admin.Id, WorkspaceRole.Admin);

        var csrf = await LoginAsync(fixture, admin.Email!);

        using var response = await DeleteAsync(
            fixture, workspace.Id, owner.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.True(await MemberExistsAsync(
            fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task CrossWorkspaceRemoval_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var ownerA = await fixture.CreateUserAsync("remove-cross-a");
        var ownerB = await fixture.CreateUserAsync("remove-cross-b");
        var target = await fixture.CreateUserAsync("remove-cross-target");

        var workspaceA = await fixture.CreateWorkspaceAsync(ownerA);
        var workspaceB = await fixture.CreateWorkspaceAsync(ownerB);

        await SetOwnerAsync(fixture, workspaceA.Id, ownerA.Id);
        await SetOwnerAsync(fixture, workspaceB.Id, ownerB.Id);
        await AddMemberAsync(
            fixture, workspaceB.Id, target.Id, WorkspaceRole.Member);

        var csrf = await LoginAsync(fixture, ownerA.Email!);

        using var response = await DeleteAsync(
            fixture, workspaceB.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await MemberExistsAsync(fixture, workspaceB.Id, target.Id));
    }

    [Fact]
    public async Task RevokedOwner_CannotRemoveMember()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-revoked-a");
        var target = await fixture.CreateUserAsync("remove-revoked-b");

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

        using var response = await DeleteAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await MemberExistsAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task MissingTarget_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-missing");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await DeleteAsync(
            fixture, workspace.Id, Guid.NewGuid().ToString(), csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousRemoval_IsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var response = await DeleteAsync(
            fixture, Guid.NewGuid(), "unknown-user", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Removal_RequiresCsrf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("remove-csrf-a");
        var target = await fixture.CreateUserAsync("remove-csrf-b");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Member);

        await LoginAsync(fixture, owner.Email!);

        using var missing = await DeleteAsync(
            fixture, workspace.Id, target.Id, null);

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        using var invalid = await DeleteAsync(
            fixture, workspace.Id, target.Id, "invalid-token");

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True(await MemberExistsAsync(fixture, workspace.Id, target.Id));
    }

    [Theory]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member, WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Member, WorkspaceRole.Admin)]
    public async Task MembershipService_UnauthorizedRoleCannotRemoveTarget(
        WorkspaceRole actorRole, WorkspaceRole targetRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("service-owner");
        var actor = await fixture.CreateUserAsync("service-actor");
        var target = await fixture.CreateUserAsync("service-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(fixture, workspace.Id, actor.Id, actorRole);
        await AddMemberAsync(
            fixture, workspace.Id, target.Id, targetRole);

        var service = new WorkspaceMembershipService(fixture.Db, TimeProvider.System);

        var removed = await service.RemoveMemberAsync(
            workspace.Id,
            actor.Id,
            target.Id,
            CancellationToken.None);

        Assert.False(removed);

        Assert.True(await MemberExistsAsync(
            fixture, workspace.Id, target.Id));
    }
}

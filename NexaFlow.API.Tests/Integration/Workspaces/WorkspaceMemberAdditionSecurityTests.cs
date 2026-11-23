using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberAdditionTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberAdditionSecurityTests
{
    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member)]
    public async Task NonOwner_CannotAddMembers(
        WorkspaceRole actorRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-root");
        var actor = await fixture.CreateUserAsync("add-actor");
        var target = await fixture.CreateUserAsync("add-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(fixture, workspace.Id, actor.Id, actorRole);

        var csrf = await LoginAsync(fixture, actor.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task DuplicateMembership_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-duplicate-a");
        var target = await fixture.CreateUserAsync("add-duplicate-b");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Admin);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Admin,
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task InactiveUser_CannotBeAdded()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-inactive-a");
        var target = await fixture.CreateUserAsync("add-inactive-b");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await fixture.Db.Users
            .Where(u => u.Id == target.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(u => u.IsActive, false));

        fixture.Db.ChangeTracker.Clear();

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task UnknownUser_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-unknown");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, Guid.NewGuid().ToString(), csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Owner_CannotAddSelf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-self");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, owner.Id, csrf);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            WorkspaceRole.Owner,
            await GetRoleAsync(fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task CrossWorkspaceAddition_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var ownerA = await fixture.CreateUserAsync("add-cross-a");
        var ownerB = await fixture.CreateUserAsync("add-cross-b");
        var target = await fixture.CreateUserAsync("add-cross-target");

        var first = await fixture.CreateWorkspaceAsync(ownerA);
        var second = await fixture.CreateWorkspaceAsync(ownerB);

        await SetOwnerAsync(fixture, first.Id, ownerA.Id);
        await SetOwnerAsync(fixture, second.Id, ownerB.Id);

        var csrf = await LoginAsync(fixture, ownerA.Email!);

        using var response = await PostAsync(
            fixture, second.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await GetRoleAsync(fixture, second.Id, target.Id));
    }

    [Fact]
    public async Task RevokedOwner_CannotAddMember()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-revoked-a");
        var target = await fixture.CreateUserAsync("add-revoked-b");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspace.Id &&
                m.UserId == owner.Id)
            .ExecuteDeleteAsync();

        fixture.Db.ChangeTracker.Clear();

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task AnonymousAddition_IsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var response = await PostAsync(
            fixture, Guid.NewGuid(), "unknown-user", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Addition_RequiresCsrf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-csrf-a");
        var target = await fixture.CreateUserAsync("add-csrf-b");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await LoginAsync(fixture, owner.Email!);

        using var missing = await PostAsync(
            fixture, workspace.Id, target.Id, null);

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        using var invalid = await PostAsync(
            fixture, workspace.Id, target.Id, "invalid-token");

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Null(await GetRoleAsync(fixture, workspace.Id, target.Id));
    }
}

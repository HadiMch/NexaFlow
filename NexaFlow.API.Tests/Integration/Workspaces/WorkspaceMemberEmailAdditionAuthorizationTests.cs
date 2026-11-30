using System.Net;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberAdditionTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberEmailAdditionTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberEmailAdditionAuthorizationTests
{
    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member)]
    public async Task NonOwner_CannotAddByEmail(
        WorkspaceRole actorRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("email-auth-owner");
        var actor = await fixture.CreateUserAsync("email-auth-actor");
        var target = await fixture.CreateUserAsync("email-auth-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(fixture, workspace.Id, actor.Id, actorRole);

        var csrf = await LoginAsync(fixture, actor.Email!);

        using var response = await PostEmailAsync(
            fixture, workspace.Id, target.Email!, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Null(
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task AnonymousRequest_IsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var response = await PostEmailAsync(
            fixture,
            Guid.NewGuid(),
            "unknown@example.com",
            null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CrossWorkspaceAddition_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();

        var ownerA = await fixture.CreateUserAsync("email-cross-a");
        var ownerB = await fixture.CreateUserAsync("email-cross-b");
        var target = await fixture.CreateUserAsync("email-cross-target");

        var first = await fixture.CreateWorkspaceAsync(ownerA);
        var second = await fixture.CreateWorkspaceAsync(ownerB);

        await SetOwnerAsync(fixture, first.Id, ownerA.Id);
        await SetOwnerAsync(fixture, second.Id, ownerB.Id);

        var csrf = await LoginAsync(fixture, ownerA.Email!);

        using var response = await PostEmailAsync(
            fixture, second.Id, target.Email!, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Null(
            await GetRoleAsync(fixture, second.Id, target.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-token")]
    public async Task Addition_RequiresValidCsrf(string? token)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-csrf-owner");
        var target = await fixture.CreateUserAsync("email-csrf-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await LoginAsync(fixture, owner.Email!);

        using var response = await PostEmailAsync(
            fixture, workspace.Id, target.Email!, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.Null(
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }
}

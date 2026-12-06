using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceDeletionHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceDeletionHttpAuthorizationTests
{
    [Theory]
    [InlineData("owner", HttpStatusCode.Accepted)]
    [InlineData("admin", HttpStatusCode.Forbidden)]
    [InlineData("member", HttpStatusCode.Forbidden)]
    [InlineData("outsider", HttpStatusCode.Forbidden)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    public async Task Deletion_EnforcesAuthorizationAndCsrf(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-auth-owner");
        var actor = await fixture.CreateUserAsync("deletion-auth-actor");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        if (scenario is "admin" or "member")
        {
            await AddMemberAsync(
                fixture,
                workspace.Id,
                actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);
        }

        string? csrf = null;

        if (scenario != "anonymous")
        {
            csrf = await LoginAsync(
                fixture,
                scenario is "admin" or "member" or "outsider"
                    ? actor.Email!
                    : owner.Email!);
        }

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var response = await RequestAsync(
            fixture,
            workspace.Id,
            csrf);

        Assert.Equal(expected, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        var deleted = expected == HttpStatusCode.Accepted;

        Assert.Equal(
            deleted
                ? WorkspaceLifecycleStatus.PendingDeletion
                : WorkspaceLifecycleStatus.Active,
            stored.LifecycleStatus);

        Assert.Equal(
            deleted,
            stored.DeletionRequestedAt.HasValue);

        Assert.Equal(
            deleted ? owner.Id : null,
            stored.DeletionRequestedByUserId);
    }
}

using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationReadAuthorizationTests
{
    [Theory]
    [InlineData("owner")]
    [InlineData("admin")]
    [InlineData("member")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    [InlineData("other-workspace")]
    [InlineData("invalid-limit")]
    [InlineData("empty-workspace")]
    public async Task Listing_EnforcesWorkspaceAuthorization(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "listing-security-owner",
            isActive: scenario != "inactive-owner");

        var actor = await fixture.CreateUserAsync(
            "listing-security-actor");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var otherWorkspace =
            await fixture.CreateWorkspaceAsync(actor);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, otherWorkspace.Id, actor.Id);

        var actorId = owner.Id;
        var workspaceId = workspace.Id;

        if (scenario is "member" or "admin")
        {
            await WorkspaceMemberRoleTestHelper.AddMemberAsync(
                fixture,
                workspace.Id,
                actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);

            actorId = actor.Id;
        }

        if (scenario == "outsider")
        {
            actorId = actor.Id;
        }

        if (scenario == "other-workspace")
        {
            actorId = actor.Id;
            workspaceId = otherWorkspace.Id;
        }

        if (scenario == "empty-workspace")
        {
            workspaceId = Guid.Empty;
        }

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (first, _, _) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            "first-listing@example.com");

        var (second, _, _) = helper.AddInvitation(
            fixture.Db,
            otherWorkspace.Id,
            actor.Id,
            "second-listing@example.com");

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationReadService(
            fixture.Db,
            new WorkspaceInvitationEligibilityService(fixture.Db),
            helper.Clock.Clock);

        var results = await service.GetAsync(
            workspaceId,
            actorId,
            limit: scenario == "invalid-limit" ? 101 : 100);

        if (scenario is "owner" or "other-workspace")
        {
            Assert.NotNull(results);

            var item = Assert.Single(results);

            Assert.Equal(
                scenario == "owner" ? first.Id : second.Id,
                item.Id);
        }
        else
        {
            Assert.Null(results);
        }
    }
}

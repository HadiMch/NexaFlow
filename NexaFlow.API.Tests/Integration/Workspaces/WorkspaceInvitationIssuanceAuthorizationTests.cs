using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceAuthorizationTests
{
    [Theory]
    [InlineData("member")]
    [InlineData("admin")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    [InlineData("pending-workspace")]
    [InlineData("unknown-user")]
    [InlineData("unknown-workspace")]
    public async Task UnauthorizedActor_CannotIssueInvitation(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-auth-owner");
        var actor = await fixture.CreateUserAsync("issuance-auth-actor");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var actorId = actor.Id;
        var workspaceId = workspace.Id;

        switch (scenario)
        {
            case "member":
            case "admin":
                fixture.Db.WorkspaceMemberships.Add(
                    new WorkspaceMembership
                    {
                        WorkspaceId = workspace.Id,
                        UserId = actor.Id,
                        Role = scenario == "admin"
                            ? WorkspaceRole.Admin
                            : WorkspaceRole.Member,
                        CreatedAt = DateTime.UtcNow
                    });

                await fixture.Db.SaveChangesAsync();
                break;

            case "inactive-owner":
                actorId = owner.Id;

                await fixture.Db.Users
                    .Where(user => user.Id == owner.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.IsActive, false));

                break;

            case "pending-workspace":
                actorId = owner.Id;

                await WorkspaceLifecycleTestHelper.MarkPendingAsync(
                    fixture, workspace.Id, owner.Id);

                break;


            case "unknown-user":
                actorId = Guid.NewGuid().ToString();
                break;

            case "unknown-workspace":
                actorId = owner.Id;
                workspaceId = Guid.NewGuid();
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db);

        var result = await service.IssueAsync(
            workspaceId,
            actorId,
            "recipient@example.com");

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Forbidden,
            result);

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspaceId ||
                item.WorkspaceId == workspace.Id));
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpIssuanceSecurityTests
{
    [Theory]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("member", HttpStatusCode.Forbidden)]
    [InlineData("admin", HttpStatusCode.Forbidden)]
    [InlineData("outsider", HttpStatusCode.Forbidden)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-email", HttpStatusCode.BadRequest)]
    public async Task InvalidIssuance_DoesNotCreateInvitation(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-security-owner");
        var actor = await fixture.CreateUserAsync("http-security-actor");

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
                scenario is "member" or "admin" or "outsider"
                    ? actor.Email!
                    : owner.Email!);
        }

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var response = await IssueAsync(
            fixture,
            workspace.Id,
            scenario == "invalid-email"
                ? "invalid-email"
                : "recipient@example.com",
            csrf);

        Assert.Equal(expected, response.StatusCode);

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item =>
                item.Invitation.WorkspaceId == workspace.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpAvailabilityTests
{
    [Theory]
    [InlineData("owner", HttpStatusCode.ServiceUnavailable)]
    [InlineData("admin", HttpStatusCode.Forbidden)]
    [InlineData("member", HttpStatusCode.Forbidden)]
    [InlineData("outsider", HttpStatusCode.Forbidden)]
    public async Task DisabledIssuance_DoesNotCreateRecords(
        string role,
        HttpStatusCode expected)
    {
        await using var fixture = new AuthenticationTestFixture(
            allowInvitationTestQueue: false);

        var owner = await fixture.CreateUserAsync(
            "disabled-invitation-owner");

        var actor = await fixture.CreateUserAsync(
            "disabled-invitation-actor");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        if (role is "admin" or "member")
        {
            await AddMemberAsync(
                fixture,
                workspace.Id,
                actor.Id,
                role == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);
        }

        var csrf = await LoginAsync(
            fixture,
            role == "owner" ? owner.Email! : actor.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            $"/api/workspaces/{workspace.Id}/invitations",
            csrf,
            new { Email = "recipient@example.com" });

        Assert.Equal(expected, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item =>
                item.Invitation.WorkspaceId == workspace.Id));

        Assert.Empty(fixture.EmailSender.Messages);

        using var session = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }
}

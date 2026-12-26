using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationConsentBypassTests
{
    [Theory]
    [InlineData("owner", false)]
    [InlineData("owner", true)]
    [InlineData("admin", false)]
    [InlineData("admin", true)]
    [InlineData("member", false)]
    [InlineData("member", true)]
    [InlineData("outsider", false)]
    [InlineData("outsider", true)]
    public async Task RetiredEndpoints_CannotBypassRecipientConsent(
        string role,
        bool byEmail)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "consent-bypass-owner");

        var actor = await fixture.CreateUserAsync(
            "consent-bypass-actor");

        var recipient = await fixture.CreateUserAsync(
            "consent-bypass-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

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
            role == "owner"
                ? owner.Email!
                : actor.Email!);

        var endpoint =
            $"/api/workspaces/{workspace.Id}/members";

        if (byEmail)
        {
            endpoint += "/by-email";
        }

        object body = byEmail
            ? new { Email = recipient.Email! }
            : new { UserId = recipient.Id };

        using var response =
            await fixture.PostWithCsrfAsync(
                endpoint, csrf, body);

        Assert.True(response.StatusCode is
            HttpStatusCode.NotFound or
            HttpStatusCode.MethodNotAllowed);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id));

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

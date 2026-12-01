using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpResponseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RecipientResponse_ConsumesInvitationExactlyOnce(
        bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-response-owner");

        var recipient = await fixture.CreateUserAsync(
            "http-response-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var csrf = await LoginAsync(fixture, recipient.Email!);

        using var response = await RespondAsync(
            fixture, invitation.Id, token, accept, csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(accept, stored.AcceptedAt.HasValue);
        Assert.Equal(!accept, stored.DeclinedAt.HasValue);

        var membership = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id);

        if (accept)
        {
            Assert.NotNull(membership);
            Assert.Equal(WorkspaceRole.Member, membership.Role);
        }
        else
        {
            Assert.Null(membership);
        }

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            storedDelivery.Status);

        Assert.Null(storedDelivery.ProtectedToken);

        using var replay = await RespondAsync(
            fixture, invitation.Id, token, accept, csrf);

        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        using var opposite = await RespondAsync(
            fixture, invitation.Id, token, !accept, csrf);

        Assert.Equal(HttpStatusCode.BadRequest, opposite.StatusCode);

        using var session = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }
}

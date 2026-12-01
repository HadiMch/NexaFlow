using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpIssuanceTests
{
    [Fact]
    public async Task OwnerIssuance_QueuesInvitationWithoutAddingMember()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-invite-owner");
        var recipient = await fixture.CreateUserAsync("http-invite-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await IssueAsync(
            fixture, workspace.Id, recipient.Email!, csrf);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        fixture.Db.ChangeTracker.Clear();

        var invitation = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item =>
                item.WorkspaceId == workspace.Id);

        Assert.Equal(recipient.NormalizedEmail,
            invitation.NormalizedRecipientEmail);

        Assert.Equal(owner.Id, invitation.InvitedByUserId);
        Assert.Null(invitation.AcceptedAt);

        var delivery = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.InvitationId == invitation.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Pending,
            delivery.Status);

        Assert.NotNull(delivery.ProtectedToken);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id));

        var firstBody =
            await response.Content.ReadAsStringAsync();

        using var repeated = await IssueAsync(
            fixture, workspace.Id, recipient.Email!, csrf);

        Assert.Equal(HttpStatusCode.Accepted, repeated.StatusCode);

        Assert.Equal(
            firstBody,
            await repeated.Content.ReadAsStringAsync());

        Assert.Equal(1, await fixture.Db.WorkspaceInvitations
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task UnknownRecipient_DoesNotRequireExistingAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("http-unknown-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        var email = $"{Guid.NewGuid():N}@example.com";

        using var response = await IssueAsync(
            fixture, workspace.Id, email, csrf);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        Assert.True(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.RecipientEmail == email));

        Assert.Equal(1, await fixture.Db.WorkspaceMemberships
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));
    }
}

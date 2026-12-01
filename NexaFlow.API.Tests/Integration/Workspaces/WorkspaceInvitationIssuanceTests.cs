using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Owner_CanIssueInvitation(bool registered)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var email = registered
            ? (await fixture.CreateUserAsync("issuance-recipient")).Email!
            : $"{Guid.NewGuid():N}@example.com";

        var helper =
            new WorkspaceInvitationIssuanceTestHelper();

        var result = await helper.CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, email);

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created,
            result);

        fixture.Db.ChangeTracker.Clear();

        var invitation = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item =>
                item.WorkspaceId == workspace.Id);

        var delivery = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item =>
                item.InvitationId == invitation.Id);

        Assert.Equal(owner.Id, invitation.InvitedByUserId);
        Assert.Equal(email, invitation.RecipientEmail);
        Assert.Equal(email.ToUpperInvariant(),
            invitation.NormalizedRecipientEmail);

        Assert.Null(invitation.AcceptedAt);
        Assert.Null(invitation.DeclinedAt);
        Assert.Null(invitation.RevokedAt);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Pending,
            delivery.Status);

        Assert.True(helper.Protector.TryUnprotect(
            invitation.Id,
            delivery.ProtectedToken,
            out var token));

        Assert.True(helper.Tokens.MatchesToken(
            token, invitation.TokenHash));

        Assert.NotEqual(token, delivery.ProtectedToken);

        Assert.Equal(1, await fixture.Db.WorkspaceMemberships
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task Owner_CannotInviteOwnEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-self");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db);

        var result = await service.IssueAsync(
            workspace.Id, owner.Id, owner.Email);

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Suppressed,
            result);

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));
    }
}

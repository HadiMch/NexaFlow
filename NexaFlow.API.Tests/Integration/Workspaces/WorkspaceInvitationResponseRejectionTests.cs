using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationResponseRejectionTests
{
    [Theory]
    [InlineData("wrong-token")]
    [InlineData("wrong-recipient")]
    [InlineData("expired")]
    [InlineData("revoked")]
    [InlineData("inactive-recipient")]
    [InlineData("unconfirmed-recipient")]
    [InlineData("inactive-owner")]
    [InlineData("demoted-owner")]
    [InlineData("changed-email")]
    [InlineData("existing-member")]
    public async Task RejectedResponse_DoesNotModifyInvitation(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "response-rejection-owner",
            isActive: scenario != "inactive-owner");

        var recipient = await fixture.CreateUserAsync(
            "response-rejection-recipient",
            emailConfirmed: scenario != "unconfirmed-recipient",
            isActive: scenario != "inactive-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        if (scenario != "demoted-owner")
        {
            await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
                fixture, workspace.Id, owner.Id);
        }

        if (scenario == "existing-member")
        {
            await WorkspaceMemberRoleTestHelper.AddMemberAsync(
                fixture, workspace.Id, recipient.Id,
                WorkspaceRole.Admin);
        }

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        if (scenario == "expired")
        {
            invitation.ExpiresAt = helper.Clock.Now;
        }

        if (scenario == "revoked")
        {
            invitation.RevokedAt = helper.Clock.Now;
        }

        await fixture.Db.SaveChangesAsync();

        if (scenario == "changed-email")
        {
            await fixture.Db.Users
                .Where(user => user.Id == recipient.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        user => user.Email,
                        "changed-" + recipient.Id + "@example.com")
                    .SetProperty(
                        user => user.NormalizedEmail,
                        "CHANGED-" + recipient.Id.ToUpper() +
                        "@EXAMPLE.COM"));
        }

        fixture.Db.ChangeTracker.Clear();

        var before = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        var beforeDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        var service = helper.CreateService(fixture.Db);

        var expected = scenario == "existing-member"
            ? WorkspaceInvitationResponseResult.AlreadyMember
            : WorkspaceInvitationResponseResult.InvalidInvitation;

        Assert.Equal(
            expected,
            await service.RespondAsync(
                invitation.Id,
                scenario == "wrong-recipient"
                    ? owner.Id : recipient.Id,
                scenario == "wrong-token"
                    ? helper.Security.Tokens.GenerateToken()
                    : token,
                true));

        var after = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
        Assert.Equal(before.TokenHash, after.TokenHash);
        Assert.Equal(before.RevokedAt, after.RevokedAt);
        Assert.Null(after.AcceptedAt);
        Assert.Null(after.DeclinedAt);

        var afterDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(beforeDelivery.Status, afterDelivery.Status);
        Assert.Equal(beforeDelivery.ProtectedToken,
            afterDelivery.ProtectedToken);
        Assert.Equal(beforeDelivery.ConcurrencyStamp,
            afterDelivery.ConcurrencyStamp);

        var membership = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id);

        if (scenario == "existing-member")
        {
            Assert.NotNull(membership);
            Assert.Equal(WorkspaceRole.Admin, membership.Role);
        }
        else
        {
            Assert.Null(membership);
        }
    }
}

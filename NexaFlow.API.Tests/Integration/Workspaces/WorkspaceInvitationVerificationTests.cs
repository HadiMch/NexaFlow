using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationVerificationTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("wrong-token", false)]
    [InlineData("malformed-token", false)]
    [InlineData("empty-token", false)]
    [InlineData("unknown-invitation", false)]
    [InlineData("wrong-recipient", false)]
    [InlineData("inactive-recipient", false)]
    [InlineData("unconfirmed-recipient", false)]
    [InlineData("expired", false)]
    [InlineData("expiration-boundary", false)]
    [InlineData("future", false)]
    [InlineData("accepted", false)]
    [InlineData("declined", false)]
    [InlineData("revoked", false)]
    [InlineData("inactive-owner", false)]
    [InlineData("demoted-owner", false)]
    public async Task Verification_EnforcesInvitationSecurity(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "verification-owner",
            isActive: scenario != "inactive-owner");

        var recipient = await fixture.CreateUserAsync(
            "verification-recipient",
            emailConfirmed: scenario != "unconfirmed-recipient",
            isActive: scenario != "inactive-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        if (scenario != "demoted-owner")
        {
            await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
                fixture, workspace.Id, owner.Id);
        }

        var helper =
            new WorkspaceInvitationIssuanceTestHelper();

        var clock =
            new WorkspaceInvitationDeliveryQueueTestHelper();

        var invitation = CreateInvitation(
            workspace.Id,
            owner.Id,
            recipient.Email!);

        invitation.CreatedAt = clock.Now.AddMinutes(-10);
        invitation.ExpiresAt = clock.Now.AddHours(1);

        var token = helper.Tokens.GenerateToken();

        invitation.TokenHash = helper.Tokens.HashToken(token);

        switch (scenario)
        {
            case "expired":
                invitation.ExpiresAt = clock.Now.AddSeconds(-1);
                break;

            case "expiration-boundary":
                invitation.ExpiresAt = clock.Now;
                break;

            case "future":
                invitation.CreatedAt = clock.Now.AddMinutes(1);
                break;

            case "accepted":
                invitation.AcceptedAt = clock.Now;
                invitation.AcceptedByUserId = recipient.Id;
                break;

            case "declined":
                invitation.DeclinedAt = clock.Now;
                break;

            case "revoked":
                invitation.RevokedAt = clock.Now;
                break;
        }

        fixture.Db.WorkspaceInvitations.Add(invitation);

        await fixture.Db.SaveChangesAsync();

        var invitationId = scenario == "unknown-invitation"
            ? Guid.NewGuid()
            : invitation.Id;

        var userId = scenario == "wrong-recipient"
            ? owner.Id
            : recipient.Id;

        var suppliedToken = scenario switch
        {
            "wrong-token" => helper.Tokens.GenerateToken(),
            "malformed-token" => "invalid-token",
            "empty-token" => string.Empty,
            _ => token
        };

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationVerificationService(
            fixture.Db,
            helper.Tokens,
            new WorkspaceInvitationRecipientVerificationService(
                fixture.Db),
            new WorkspaceInvitationEligibilityService(fixture.Db),
            clock.Clock);

        var verified = await service.VerifyAsync(
            invitationId, userId, suppliedToken);

        if (expected)
        {
            Assert.NotNull(verified);
            Assert.Equal(invitation.Id, verified.Id);
            Assert.Equal(workspace.Id, verified.WorkspaceId);
        }
        else
        {
            Assert.Null(verified);
        }

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(
            invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(invitation.AcceptedAt, stored.AcceptedAt);
        Assert.Equal(invitation.DeclinedAt, stored.DeclinedAt);
        Assert.Equal(invitation.RevokedAt, stored.RevokedAt);

        Assert.Equal(1, await fixture.Db.WorkspaceMemberships
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }
}

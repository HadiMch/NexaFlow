using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationPersistenceTests
{
    [Fact]
    public async Task ValidInvitation_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(workspace.Id, stored.WorkspaceId);
        Assert.Equal(owner.Id, stored.InvitedByUserId);
        Assert.Equal(invitation.RecipientEmail, stored.RecipientEmail);
        Assert.Equal(invitation.NormalizedRecipientEmail,
            stored.NormalizedRecipientEmail);
        Assert.Equal(invitation.TokenHash, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.True(stored.ExpiresAt > stored.CreatedAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.AcceptedByUserId);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.RevokedAt);
        Assert.NotEqual(Guid.Empty, stored.ConcurrencyStamp);
    }

    [Theory]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("revoked")]
    public async Task TerminalInvitation_AllowsReplacement(
        string state)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-replace");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var terminalTime = invitation.CreatedAt.AddSeconds(1);

        switch (state)
        {
            case "accepted":
                invitation.AcceptedAt = terminalTime;
                invitation.AcceptedByUserId = Guid.NewGuid().ToString();
                break;
            case "declined":
                invitation.DeclinedAt = terminalTime;
                break;
            case "revoked":
                invitation.RevokedAt = terminalTime;
                break;
        }

        fixture.Db.WorkspaceInvitations.Add(invitation);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.WorkspaceInvitations.Add(
            CreateInvitation(workspace.Id, owner.Id));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.WorkspaceInvitations
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task DifferentRecipients_CanHavePendingInvitations()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-recipients");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceInvitations.AddRange(
            CreateInvitation(workspace.Id, owner.Id, "first@example.com"),
            CreateInvitation(workspace.Id, owner.Id, "second@example.com"));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.WorkspaceInvitations
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task SameRecipient_CanBeInvitedToDifferentWorkspaces()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-workspaces");

        var first = await fixture.CreateWorkspaceAsync(owner);
        var second = await fixture.CreateWorkspaceAsync(owner);

        var email = $"{Guid.NewGuid():N}@example.com";

        fixture.Db.WorkspaceInvitations.AddRange(
            CreateInvitation(first.Id, owner.Id, email),
            CreateInvitation(second.Id, owner.Id, email));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.WorkspaceInvitations
            .CountAsync(item => item.RecipientEmail == email));
    }
}

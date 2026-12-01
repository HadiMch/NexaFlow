using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationConstraintTests
{
    [Theory]
    [InlineData("expiration", "Expiration")]
    [InlineData("terminal", "TerminalState")]
    [InlineData("accepted-before", "AcceptedAt")]
    [InlineData("accepted-expired", "AcceptedAt")]
    [InlineData("declined-before", "DeclinedAt")]
    [InlineData("declined-expired", "DeclinedAt")]
    [InlineData("revoked-before", "RevokedAt")]
    [InlineData("missing-acceptor", "AcceptanceIdentity")]
    [InlineData("unexpected-acceptor", "AcceptanceIdentity")]
    [InlineData("blank-acceptor", "AcceptanceIdentity")]
    [InlineData("hash-short", "TokenHash")]
    [InlineData("hash-invalid", "TokenHash")]
    [InlineData("hash-lowercase", "TokenHash")]
    [InlineData("empty-id", "Identifiers")]
    [InlineData("empty-stamp", "Identifiers")]
    [InlineData("blank-email", "RequiredValues")]
    [InlineData("blank-owner", "RequiredValues")]
    [InlineData("blank-normalized-email", "RequiredValues")]
    public async Task InvalidInvitation_IsRejectedByDatabase(
        string scenario,
        string constraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-constraint");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(workspace.Id, owner.Id);

        switch (scenario)
        {
            case "expiration":
                invitation.ExpiresAt = invitation.CreatedAt;
                break;
            case "terminal":
                invitation.DeclinedAt = invitation.CreatedAt;
                invitation.RevokedAt = invitation.CreatedAt;
                break;
            case "accepted-before":
                invitation.AcceptedAt = invitation.CreatedAt.AddSeconds(-1);
                invitation.AcceptedByUserId = owner.Id;
                break;
            case "accepted-expired":
                invitation.AcceptedAt = invitation.ExpiresAt;
                invitation.AcceptedByUserId = owner.Id;
                break;
            case "declined-before":
                invitation.DeclinedAt = invitation.CreatedAt.AddSeconds(-1);
                break;
            case "declined-expired":
                invitation.DeclinedAt = invitation.ExpiresAt;
                break;
            case "revoked-before":
                invitation.RevokedAt = invitation.CreatedAt.AddSeconds(-1);
                break;
            case "missing-acceptor":
                invitation.AcceptedAt = invitation.CreatedAt;
                break;
            case "unexpected-acceptor":
                invitation.AcceptedByUserId = owner.Id;
                break;
            case "blank-acceptor":
                invitation.AcceptedAt = invitation.CreatedAt;
                invitation.AcceptedByUserId = " ";
                break;
            case "hash-short":
                invitation.TokenHash = "ABCD";
                break;
            case "hash-invalid":
                invitation.TokenHash = new string('Z', 64);
                break;
            case "hash-lowercase":
                invitation.TokenHash = new string('a', 64);
                break;
            case "empty-id":
                invitation.Id = Guid.Empty;
                break;
            case "empty-stamp":
                invitation.ConcurrencyStamp = Guid.Empty;
                break;
            case "blank-email":
                invitation.RecipientEmail = " ";
                break;
            case "blank-owner":
                invitation.InvitedByUserId = " ";
                break;
            case "blank-normalized-email":
                invitation.NormalizedRecipientEmail = " ";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        fixture.Db.WorkspaceInvitations.Add(invitation);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal($"CK_WorkspaceInvitations_{constraint}",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}

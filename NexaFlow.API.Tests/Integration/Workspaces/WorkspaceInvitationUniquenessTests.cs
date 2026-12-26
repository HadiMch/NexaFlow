using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationUniquenessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DuplicatePendingRecipient_IsRejected(
        bool expired)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-duplicate");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var first = CreateInvitation(
            workspace.Id, owner.Id, "member@example.com");

        if (expired)
        {
            first.CreatedAt = DateTime.UtcNow.AddDays(-2);
            first.ExpiresAt = DateTime.UtcNow.AddDays(-1);
        }

        fixture.Db.WorkspaceInvitations.Add(first);
        await fixture.Db.SaveChangesAsync();

        var second = CreateInvitation(
            workspace.Id, owner.Id, "MEMBER@example.com");

        fixture.Db.WorkspaceInvitations.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal("UX_WorkspaceInvitations_PendingRecipient",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(1, await fixture.Db.WorkspaceInvitations
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task DuplicateTokenHash_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("invite-token");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var first = CreateInvitation(
            workspace.Id, owner.Id, "first@example.com");

        fixture.Db.WorkspaceInvitations.Add(first);
        await fixture.Db.SaveChangesAsync();

        var second = CreateInvitation(
            workspace.Id, owner.Id, "second@example.com");

        second.TokenHash = first.TokenHash;

        fixture.Db.WorkspaceInvitations.Add(second);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal("IX_WorkspaceInvitations_TokenHash",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();
    }
}

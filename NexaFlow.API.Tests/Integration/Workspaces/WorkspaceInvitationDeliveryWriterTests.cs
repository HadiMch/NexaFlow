using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryWriterTests
{
    [Fact]
    public async Task Enqueue_PersistsRecoverableProtectedToken()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("writer-success");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryWriterTestHelper();

        var token = helper.AssignToken(invitation);

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            fixture.Db.WorkspaceInvitations.Add(invitation);

            helper.CreateWriter(fixture.Db)
                .Enqueue(invitation, token);

            await fixture.Db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item =>
                item.InvitationId == invitation.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Pending,
            stored.Status);

        Assert.NotNull(stored.ProtectedToken);
        Assert.NotEqual(token, stored.ProtectedToken);

        Assert.True(helper.Protector.TryUnprotect(
            invitation.Id,
            stored.ProtectedToken,
            out var recovered));

        Assert.Equal(token, recovered);

        Assert.True(helper.Tokens.MatchesToken(
            recovered, invitation.TokenHash));
    }

    [Fact]
    public async Task Enqueue_RequiresTransaction()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("writer-no-tx");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryWriterTestHelper();

        var token = helper.AssignToken(invitation);

        Assert.Throws<InvalidOperationException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(invitation, token));

        Assert.Empty(fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitationDelivery>());
    }

    [Fact]
    public async Task Rollback_RemovesInvitationAndDelivery()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("writer-rollback");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryWriterTestHelper();

        var token = helper.AssignToken(invitation);

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            fixture.Db.WorkspaceInvitations.Add(invitation);

            helper.CreateWriter(fixture.Db)
                .Enqueue(invitation, token);

            await fixture.Db.SaveChangesAsync();

            await transaction.RollbackAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item => item.Id == invitation.Id));

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item =>
                item.InvitationId == invitation.Id));
    }
}

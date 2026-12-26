using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnerNameTransferTests
{
    [Fact]
    public async Task SuccessfulTransfer_UpdatesAndClearsNormalizedNames()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("name-transfer-owner");
        var recipient = await fixture.CreateUserAsync("name-transfer-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerNameAsync(fixture, workspace.Id, owner.Id, "Operations");

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = recipient.Id,
            Role = WorkspaceRole.Admin,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new WorkspaceOwnershipTransferRoleService(fixture.Db);

        Assert.True(await service.TransferAsync(
            workspace.Id, owner.Id, recipient.Id));

        await transaction.CommitAsync();

        fixture.Db.ChangeTracker.Clear();

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToDictionaryAsync(member => member.UserId);

        Assert.Equal(WorkspaceRole.Admin, memberships[owner.Id].Role);
        Assert.Null(memberships[owner.Id].NormalizedWorkspaceName);

        Assert.Equal(WorkspaceRole.Owner, memberships[recipient.Id].Role);
        Assert.Equal(
            "OPERATIONS",
            memberships[recipient.Id].NormalizedWorkspaceName);
    }

    [Fact]
    public async Task Transfer_NameConflict_RollsBackBothRoleChanges()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var originalOwner = await fixture.CreateUserAsync("rollback-owner");
        var recipient = await fixture.CreateUserAsync("rollback-recipient");

        var firstWorkspace =
            await fixture.CreateWorkspaceAsync(originalOwner);

        var secondWorkspace =
            await fixture.CreateWorkspaceAsync(recipient);

        await SetOwnerNameAsync(
            fixture, firstWorkspace.Id, originalOwner.Id, "Operations");

        await SetOwnerNameAsync(
            fixture, secondWorkspace.Id, recipient.Id, "Operations");

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = firstWorkspace.Id,
            UserId = recipient.Id,
            Role = WorkspaceRole.Admin,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new WorkspaceOwnershipTransferRoleService(fixture.Db);

        var exception = await Record.ExceptionAsync(
            () => service.TransferAsync(
                firstWorkspace.Id,
                originalOwner.Id,
                recipient.Id));

        await transaction.RollbackAsync();

        var postgres = FindPostgresException(exception);

        Assert.NotNull(postgres);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres!.SqlState);
        Assert.Equal(
            "UX_WorkspaceMemberships_Owner_NormalizedName",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        var firstMemberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == firstWorkspace.Id)
            .ToDictionaryAsync(member => member.UserId);

        Assert.Equal(
            WorkspaceRole.Owner,
            firstMemberships[originalOwner.Id].Role);

        Assert.Equal(
            "OPERATIONS",
            firstMemberships[originalOwner.Id].NormalizedWorkspaceName);

        Assert.Equal(
            WorkspaceRole.Admin,
            firstMemberships[recipient.Id].Role);

        Assert.Null(firstMemberships[recipient.Id].NormalizedWorkspaceName);

        var recipientSecondWorkspace = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .SingleAsync(member =>
                member.WorkspaceId == secondWorkspace.Id &&
                member.UserId == recipient.Id);

        Assert.Equal(WorkspaceRole.Owner, recipientSecondWorkspace.Role);
        Assert.Equal(
            "OPERATIONS",
            recipientSecondWorkspace.NormalizedWorkspaceName);
    }

    private static async Task SetOwnerNameAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string ownerId,
        string name)
    {
        var workspace = await fixture.Db.Workspaces
            .SingleAsync(item => item.Id == workspaceId);

        workspace.Name = name;

        var membership = await fixture.Db.WorkspaceMemberships
            .SingleAsync(member =>
                member.WorkspaceId == workspaceId &&
                member.UserId == ownerId);

        membership.Role = WorkspaceRole.Owner;

        membership.NormalizedWorkspaceName =
            WorkspaceNameNormalizer.Normalize(name);
    }

    private static PostgresException? FindPostgresException(
        Exception? exception)
    {
        for (var current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgres)
                return postgres;
        }

        return null;
    }
}
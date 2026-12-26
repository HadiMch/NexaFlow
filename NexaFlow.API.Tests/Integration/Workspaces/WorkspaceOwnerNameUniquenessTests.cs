using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnerNameUniquenessTests
{
    [Fact]
    public async Task SameOwner_CannotOwnNamesDifferingOnlyByCaseAndWhitespace()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("owner-name-duplicate");

        var first = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerNameAsync(
            fixture, first.Id, owner.Id, "  Operations  ");

        await fixture.Db.SaveChangesAsync();

        var second = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerNameAsync(
            fixture, second.Id, owner.Id, "operations");

        var exception = await Record.ExceptionAsync(
            () => fixture.Db.SaveChangesAsync());

        var postgres = FindPostgresException(exception);

        Assert.NotNull(postgres);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres!.SqlState);
        Assert.Equal(
            "UX_WorkspaceMemberships_Owner_NormalizedName",
            postgres.ConstraintName);
    }

    [Fact]
    public async Task DifferentOwners_CanOwnTheSameNormalizedName()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var firstOwner = await fixture.CreateUserAsync("owner-name-first");
        var secondOwner = await fixture.CreateUserAsync("owner-name-second");

        var first = await fixture.CreateWorkspaceAsync(firstOwner);
        var second = await fixture.CreateWorkspaceAsync(secondOwner);

        await SetOwnerNameAsync(
            fixture, first.Id, firstOwner.Id, "Shared Operations");

        await SetOwnerNameAsync(
            fixture, second.Id, secondOwner.Id, " shared operations ");

        await fixture.Db.SaveChangesAsync();

        var count = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .CountAsync(member =>
                member.Role == WorkspaceRole.Owner &&
                member.NormalizedWorkspaceName == "SHARED OPERATIONS");

        Assert.Equal(2, count);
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
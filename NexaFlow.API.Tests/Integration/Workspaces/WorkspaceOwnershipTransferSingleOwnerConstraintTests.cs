using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferSingleOwnerConstraintTests
{
    [Theory]
    [InlineData("insert")]
    [InlineData("promote")]
    public async Task Database_RejectsSecondOwner(string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        if (operation == "insert")
        {
            var other = await fixture.CreateUserAsync(
                "duplicate-owner");

            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = other.Id,
                    Role = WorkspaceRole.Owner,
                    CreatedAt = DateTime.UtcNow
                });

            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => fixture.Db.SaveChangesAsync());

            AssertUniqueViolation(exception.InnerException);
        }
        else
        {
            var exception =
                await Assert.ThrowsAsync<PostgresException>(
                    () => fixture.Db.WorkspaceMemberships
                        .Where(member =>
                            member.WorkspaceId == workspace.Id &&
                            member.UserId == recipient.Id)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                member => member.Role,
                                WorkspaceRole.Owner)));

            AssertUniqueViolation(exception);
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }

    private static void AssertUniqueViolation(Exception? exception)
    {
        var postgres = Assert.IsType<PostgresException>(exception);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_WorkspaceMemberships_SingleOwner",
            postgres.ConstraintName);
    }
}

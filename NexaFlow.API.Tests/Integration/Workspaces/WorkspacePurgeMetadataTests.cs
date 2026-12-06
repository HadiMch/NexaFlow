using Microsoft.EntityFrameworkCore;
using Npgsql;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeMetadataTests
{
    [Fact]
    public async Task MissingPurgeDeadline_IsRejectedByDatabase()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-metadata");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var exception = await Assert.ThrowsAsync<PostgresException>(
            async () => await fixture.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    item => item.PurgeEligibleAt,
                    (DateTime?)null)));

        Assert.Equal("23514", exception.SqlState);

        Assert.True(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));
    }

    [Fact]
    public async Task MissingDeletionRequester_IsRejectedByDatabase()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-requester");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var exception = await Assert.ThrowsAsync<PostgresException>(
            async () => await fixture.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    item => item.DeletionRequestedByUserId,
                    (string?)null)));

        Assert.Equal("23514", exception.SqlState);

        Assert.True(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));
    }
}
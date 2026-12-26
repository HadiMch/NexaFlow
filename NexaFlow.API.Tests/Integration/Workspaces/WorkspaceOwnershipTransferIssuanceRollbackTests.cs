using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceRollbackTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task PersistenceFailure_RollsBackTransfer(
        WorkspaceRole recipientRole)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture, recipientRole);

        var interceptor =
            new WorkspaceOwnershipTransferIssuanceFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var failingDb = new AppDbContext(options);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(failingDb).IssueAsync(
                workspace.Id, owner.Id, recipient.Id));

        Assert.Equal(
            "Simulated ownership transfer persistence failure.",
            exception.Message);

        Assert.True(interceptor.Triggered);

        Assert.Empty(failingDb.ChangeTracker.Entries());

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(WorkspaceRole.Owner,
            memberships.Single(member =>
                member.UserId == owner.Id).Role);

        Assert.Equal(recipientRole,
            memberships.Single(member =>
                member.UserId == recipient.Id).Role);

        var retry = await CreateService(fixture.Db).IssueAsync(
            workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            retry.Status);
    }
}

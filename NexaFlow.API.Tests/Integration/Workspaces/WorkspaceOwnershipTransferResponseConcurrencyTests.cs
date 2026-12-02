using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OverlappingResponses_OnlyOneSucceeds(
        bool secondAccept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var transferId = issuance.TransferId!.Value;

        var interceptor =
            new WorkspaceInvitationIssuanceConcurrencyInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var first = CreateResponseService(firstDb).RespondAsync(
            transferId, recipient.Id, true, timeout.Token);

        var second = CreateResponseService(secondDb).RespondAsync(
            transferId, recipient.Id, secondAccept, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(first, second);
        }

        var results = await Task.WhenAll(first, second);

        var winner = Assert.Single(results, result =>
            result is WorkspaceOwnershipTransferResponseResult.Accepted
                or WorkspaceOwnershipTransferResponseResult.Declined);

        Assert.Single(results, result =>
            result is WorkspaceOwnershipTransferResponseResult.Conflict
                or WorkspaceOwnershipTransferResponseResult.Unavailable);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transferId);

        Assert.True(
            (stored.AcceptedAt != null) ^
            (stored.DeclinedAt != null));

        var owners = await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.Role == WorkspaceRole.Owner)
            .ToListAsync();

        Assert.Equal(
            winner == WorkspaceOwnershipTransferResponseResult.Accepted
                ? recipient.Id : owner.Id,
            Assert.Single(owners).UserId);
    }
}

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
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancellationAndResponse_OnlyOneSucceeds(
        bool accept)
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

        var id = issuance.TransferId!.Value;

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

        var cancel = CreateCancellationService(firstDb)
            .CancelAsync(
                workspace.Id, id, owner.Id, timeout.Token);

        var response = CreateResponseService(secondDb)
            .RespondAsync(
                id, recipient.Id, accept, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(cancel, response);
        }

        var cancelled = await cancel ==
            WorkspaceOwnershipTransferCancellationResult.Cancelled;

        var responded = await response is
            WorkspaceOwnershipTransferResponseResult.Accepted or
            WorkspaceOwnershipTransferResponseResult.Declined;

        Assert.True(cancelled ^ responded);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Equal(cancelled, stored.CancelledAt.HasValue);
        Assert.Equal(responded && accept, stored.AcceptedAt.HasValue);
        Assert.Equal(responded && !accept, stored.DeclinedAt.HasValue);

        var currentOwner = await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.Role == WorkspaceRole.Owner)
            .Select(member => member.UserId)
            .SingleAsync();

        Assert.Equal(
            responded && accept ? recipient.Id : owner.Id,
            currentOwner);
    }
}

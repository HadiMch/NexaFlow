using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferDeterministicConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OverlappingRequests_PreserveSinglePendingTransfer(
        bool differentRecipients)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var secondRecipientId = recipient.Id;

        if (differentRecipients)
        {
            var second = await fixture.CreateUserAsync("second-target");

            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = second.Id,
                    Role = WorkspaceRole.Admin
                });

            await fixture.Db.SaveChangesAsync();

            secondRecipientId = second.Id;
        }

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

        var first = CreateService(firstDb).IssueAsync(
            workspace.Id, owner.Id, recipient.Id, timeout.Token);

        var secondTask = CreateService(secondDb).IssueAsync(
            workspace.Id, owner.Id, secondRecipientId, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(first, secondTask);
        }

        var results = await Task.WhenAll(first, secondTask);

        Assert.Single(results, result =>
            result.Status ==
                WorkspaceOwnershipTransferIssuanceStatus.Created);

        Assert.Single(results, result =>
            result.Status is
                WorkspaceOwnershipTransferIssuanceStatus.Conflict or
                WorkspaceOwnershipTransferIssuanceStatus.PendingTransferExists);

        var stored = Assert.Single(
            await fixture.Db.WorkspaceOwnershipTransfers
                .AsNoTracking()
                .Where(item => item.WorkspaceId == workspace.Id)
                .ToListAsync());

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);
    }
}

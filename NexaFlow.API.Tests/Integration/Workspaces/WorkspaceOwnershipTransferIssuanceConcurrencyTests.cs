using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentRequests_OnlyOneCreatesTransfer(
        bool differentRecipients)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var secondRecipientId = recipient.Id;

        if (differentRecipients)
        {
            var second = await fixture.CreateUserAsync(
                "second-recipient");

            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = second.Id,
                    Role = WorkspaceRole.Member
                });

            await fixture.Db.SaveChangesAsync();

            secondRecipientId = second.Id;
        }

        fixture.Db.ChangeTracker.Clear();

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            CreateService(firstDb).IssueAsync(
                workspace.Id, owner.Id,
                recipient.Id, timeout.Token),
            CreateService(secondDb).IssueAsync(
                workspace.Id, owner.Id,
                secondRecipientId, timeout.Token));

        Assert.Single(results, result =>
            result.Status ==
                WorkspaceOwnershipTransferIssuanceStatus.Created);

        Assert.Single(results, result =>
            result.Status is
                WorkspaceOwnershipTransferIssuanceStatus.Conflict or
                WorkspaceOwnershipTransferIssuanceStatus.PendingTransferExists);

        Assert.Equal(1,
            await fixture.Db.WorkspaceOwnershipTransfers
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id));
    }
}

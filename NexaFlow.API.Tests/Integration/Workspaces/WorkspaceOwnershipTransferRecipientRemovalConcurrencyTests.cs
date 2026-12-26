using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferSecurityConcurrencyTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferRecipientRemovalConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRecipientRemoval_PreventsAcceptance()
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

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AspNetUsers");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var operation = CreateResponseService(db)
            .RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id, true, timeout.Token);

        var result = await InterleaveAsync(
            operation,
            interceptor,
            async () =>
            {
                Assert.True(
                    await new WorkspaceMembershipService(fixture.Db, TimeProvider.System)
                        .RemoveMemberAsync(
                            workspace.Id, owner.Id,
                            recipient.Id, timeout.Token));
            },
            timeout.Token);

        Assert.Contains(result, new[]
        {
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            WorkspaceOwnershipTransferResponseResult.Conflict
        });

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == recipient.Id));

        Assert.Null(await fixture.Db.WorkspaceOwnershipTransfers
            .Where(item => item.Id == issuance.TransferId)
            .Select(item => item.AcceptedAt)
            .SingleAsync());
    }
}

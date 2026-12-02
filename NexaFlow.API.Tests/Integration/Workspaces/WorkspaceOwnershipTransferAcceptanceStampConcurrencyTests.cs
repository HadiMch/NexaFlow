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

public sealed class WorkspaceOwnershipTransferAcceptanceStampConcurrencyTests
{
    [Fact]
    public async Task ConcurrentStampRotation_PreventsAcceptance()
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

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, recipient.Id);

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AspNetUsers");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var id = issuance.TransferId!.Value;

        var operation = CreateResponseService(db).RespondAsync(
            id, recipient.Id, true, timeout.Token,
            expectedSecurityStamp: recipient.SecurityStamp,
            requirePasswordConfirmation: true,
            sessionId: sessionId);

        var result = await InterleaveAsync(
            operation,
            interceptor,
            async () =>
            {
                var affected = await fixture.Db.Users
                    .Where(user => user.Id == recipient.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.SecurityStamp,
                            Guid.NewGuid().ToString()),
                        timeout.Token);

                Assert.Equal(1, affected);
            },
            timeout.Token);

        Assert.Contains(result, new[]
        {
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            WorkspaceOwnershipTransferResponseResult.Conflict
        });

        Assert.Null(await fixture.Db.WorkspaceOwnershipTransfers
            .Where(item => item.Id == id)
            .Select(item => item.AcceptedAt)
            .SingleAsync());

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }
}

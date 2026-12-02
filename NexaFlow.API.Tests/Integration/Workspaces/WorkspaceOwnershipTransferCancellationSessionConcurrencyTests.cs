using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferSecurityConcurrencyTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationSessionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRevocation_PreventsCancellation()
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
                .CreateSessionAsync(fixture.Db, owner.Id);

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AccountSessions");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var id = issuance.TransferId!.Value;

        var operation = CreateCancellationService(db).CancelAsync(
            workspace.Id, id, owner.Id,
            timeout.Token, sessionId: sessionId);

        var result = await InterleaveAsync(
            operation,
            interceptor,
            async () =>
            {
                var revocation = new AccountSessionRevocationService(
                    fixture.Db, TimeProvider.System);

                Assert.True(await revocation.RevokeAsync(
                    owner.Id, sessionId,
                    AccountSessionRevocationReasons.Logout,
                    timeout.Token));
            },
            timeout.Token);

        Assert.Contains(result, new[]
        {
            WorkspaceOwnershipTransferCancellationResult.Forbidden,
            WorkspaceOwnershipTransferCancellationResult.Conflict
        });

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
    }
}

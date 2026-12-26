using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferSecurityConcurrencyTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceSessionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRevocation_PreventsIssuance()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, owner.Id);

        Assert.NotEqual(Guid.Empty, sessionId);

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AccountSessions");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var operation = CreateService(db).IssueAsync(
            workspace.Id, owner.Id, recipient.Id,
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

        Assert.Contains(result.Status, new[]
        {
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            WorkspaceOwnershipTransferIssuanceStatus.Conflict
        });

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.NotNull(await fixture.Db.AccountSessions
            .Where(item => item.Id == sessionId)
            .Select(item => item.RevokedAt)
            .SingleAsync());
    }
}

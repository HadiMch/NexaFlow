using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferSecurityConcurrencyTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceStampConcurrencyTests
{
    [Fact]
    public async Task ConcurrentStampRotation_PreventsIssuance()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, owner.Id);

        var stamp = owner.SecurityStamp;

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AspNetUsers");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var operation = CreateService(db).IssueAsync(
            workspace.Id, owner.Id, recipient.Id,
            timeout.Token,
            expectedSecurityStamp: stamp,
            requirePasswordConfirmation: true,
            sessionId: sessionId);

        var result = await InterleaveAsync(
            operation,
            interceptor,
            async () =>
            {
                var affected = await fixture.Db.Users
                    .Where(user => user.Id == owner.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.SecurityStamp,
                            Guid.NewGuid().ToString()),
                        timeout.Token);

                Assert.Equal(1, affected);
            },
            timeout.Token);

        Assert.Contains(result.Status, new[]
        {
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            WorkspaceOwnershipTransferIssuanceStatus.Conflict
        });

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}

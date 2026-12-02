using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferSessionBoundaryTests
{
    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var guard = new WorkspaceOwnershipTransferSessionGuard(
            fixture.Db, TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => guard.AcquireAsync(Guid.NewGuid(), "user"));
    }

    [Fact]
    public async Task CancelledOperation_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        var guard = new WorkspaceOwnershipTransferSessionGuard(
            fixture.Db, TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => guard.AcquireAsync(
                Guid.NewGuid(),
                "user",
                cancellation.Token));

        await transaction.RollbackAsync();
    }
}

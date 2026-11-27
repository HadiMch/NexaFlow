using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionSafetyTests
{
    [Fact]
    public async Task PreCancelledConfirmation_PreservesRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-cancelled");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ConfirmAsync(
                fixture,
                CreateDto(request.Id, token),
                cancellation.Token));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);
    }

    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-existing-transaction");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<PasswordResetConfirmationService>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(
                CreateDto(request.Id, token)));

        Assert.Same(
            transaction,
            db.Database.CurrentTransaction);

        await transaction.RollbackAsync();

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
    }
}

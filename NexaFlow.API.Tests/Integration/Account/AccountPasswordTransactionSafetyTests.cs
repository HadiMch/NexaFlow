using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordTransactionSafetyTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-existing-transaction");

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(fixture)
                .ChangePasswordAsync(user, CreateRequest()));

        Assert.Same(
            transaction,
            fixture.Db.Database.CurrentTransaction);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task PendingDatabaseChanges_AreRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-pending-changes");

        var other = await fixture.CreateUserAsync(
            "password-unrelated-account");

        var originalName = other.FirstName;

        other.FirstName = "Uncommitted modification";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(fixture)
                .ChangePasswordAsync(user, CreateRequest()));

        Assert.True(fixture.Db.ChangeTracker.HasChanges());

        var stored = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(originalName, stored.FirstName);
    }

    [Fact]
    public async Task PreCancelledOperation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-pre-cancelled");

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(fixture)
                .ChangePasswordAsync(
                    user,
                    CreateRequest(),
                    cancellation.Token));
    }

    [Fact]
    public async Task StaleSecurityStamp_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-stale-stamp");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountPasswordService>();

        var staleAccount = await db.Users.SingleAsync(
            item => item.Id == user.Id);

        var update = await fixture.Users
            .UpdateSecurityStampAsync(user);

        Assert.True(update.Succeeded);

        var result = await service.ChangePasswordAsync(
            staleAccount,
            CreateRequest());

        Assert.False(result.Succeeded);

        Assert.Contains(
            result.Errors,
            error => error.Code == "ConcurrencyFailure");

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));
    }
}

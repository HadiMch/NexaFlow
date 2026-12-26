using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupSafeguardTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await using var transaction =
            await test.Db.Database.BeginTransactionAsync();

        var service = test.CreateCleanup(DateTime.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteExpiredAsync());

        Assert.Same(
            transaction,
            test.Db.Database.CurrentTransaction);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task PendingChanges_AreNotDiscarded()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var workspace = new Workspace
        {
            Name = "Unrelated pending workspace"
        };

        test.Db.Workspaces.Add(workspace);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateCleanup(DateTime.UtcNow)
                .DeleteExpiredAsync());

        Assert.Equal(
            EntityState.Added,
            test.Db.Entry(workspace).State);

        test.Db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task CancelledCleanup_PreservesAccount()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateCleanup(now)
                .DeleteEligibleAccountAsync(
                    user.Id, cancellation.Token));

        Assert.True(await test.Db.Users
            .AnyAsync(item => item.Id == user.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task InvalidAccountIdentifier_IsRejected(
        string userId)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            test.CreateCleanup(DateTime.UtcNow)
                .DeleteEligibleAccountAsync(userId));
    }
}

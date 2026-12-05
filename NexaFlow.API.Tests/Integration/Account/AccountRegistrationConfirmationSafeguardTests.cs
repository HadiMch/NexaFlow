using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationSafeguardTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        await using var transaction =
            await test.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateConfirmation().ConfirmAsync(request));

        Assert.Same(
            transaction,
            test.Db.Database.CurrentTransaction);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task UnsavedChanges_AreNotDiscarded()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var workspace = new Workspace
        {
            Name = "Unrelated unsaved workspace"
        };

        test.Db.Workspaces.Add(workspace);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateConfirmation().ConfirmAsync(request));

        Assert.Equal(
            EntityState.Added,
            test.Db.Entry(workspace).State);

        test.Db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task CancelledConfirmation_LeavesAccountUnverified()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateConfirmation()
                .ConfirmAsync(request, cancellation.Token));

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);

        var registration =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == request.RequestId);

        Assert.Null(registration.ConsumedAt);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));
    }
}

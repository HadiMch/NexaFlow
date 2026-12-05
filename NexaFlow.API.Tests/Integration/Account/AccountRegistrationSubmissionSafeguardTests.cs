using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionSafeguardTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await using var transaction =
            await test.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateService().SubmitAsync(
                test.CreateRequest()));

        Assert.Same(
            transaction,
            test.Db.Database.CurrentTransaction);

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Email == test.Email));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task UnsavedChanges_AreRejectedWithoutDiscardingThem()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var workspace = new Workspace
        {
            Name = "Unrelated unsaved workspace"
        };

        test.Db.Workspaces.Add(workspace);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateService().SubmitAsync(
                test.CreateRequest()));

        Assert.Equal(
            EntityState.Added,
            test.Db.Entry(workspace).State);

        Assert.True(test.Db.ChangeTracker.HasChanges());

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Email == test.Email));

        test.Db.ChangeTracker.Clear();
    }
}

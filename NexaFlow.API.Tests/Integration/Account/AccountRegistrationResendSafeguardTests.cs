using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendSafeguardTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await using var transaction =
            await test.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateResend().ResendAsync(
                new ResendRegistrationVerificationDto
                {
                    Email = test.Email
                }));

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

        var workspace = new Workspace
        {
            Name = "Unrelated pending workspace"
        };

        test.Db.Workspaces.Add(workspace);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            test.CreateResend().ResendAsync(
                new ResendRegistrationVerificationDto
                {
                    Email = test.Email
                }));

        Assert.Equal(
            EntityState.Added,
            test.Db.Entry(workspace).State);

        test.Db.ChangeTracker.Clear();
    }
}

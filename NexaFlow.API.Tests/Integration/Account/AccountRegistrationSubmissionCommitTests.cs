using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionCommitTests
{
    [Fact]
    public async Task CommitFailure_LeavesNoPartialRegistration()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var interceptor =
            new AccountRegistrationCommitFailureInterceptor();

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                test.CreateService(scope.Db, scope.Users)
                    .SubmitAsync(test.CreateRequest()));

        Assert.Equal(
            "Simulated registration commit failure.",
            exception.Message);

        Assert.Equal(1, interceptor.Failures);

        var normalized =
            test.Users.NormalizeEmail(test.Email);

        Assert.False(await test.Db.Users
            .AnyAsync(item =>
                item.NormalizedEmail == normalized));

        Assert.False(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.NormalizedEmail == normalized));

        Assert.False(await test.Db.AccountRegistrationDeliveries
            .AnyAsync(item =>
                item.Registration.NormalizedEmail == normalized));

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await test.CreateService()
                .SubmitAsync(test.CreateRequest()));

        Assert.Equal(1, await test.Db.Users
            .CountAsync(item =>
                item.NormalizedEmail == normalized));

        Assert.Equal(1, await test.Db.PendingAccountRegistrations
            .CountAsync(item =>
                item.NormalizedEmail == normalized));
    }
}

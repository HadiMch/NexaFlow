using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionRollbackTests
{
    [Theory]
    [InlineData("account")]
    [InlineData("verification")]
    [InlineData("delivery")]
    public async Task PersistenceFailure_RollsBackEntireRegistration(
        string stage)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var interceptor =
            new AccountRegistrationSubmissionFailureInterceptor(stage);

        await using var scope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var service = test.CreateService(
            scope.Db, scope.Users);

        var normalized = test.Users.NormalizeEmail(test.Email);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SubmitAsync(test.CreateRequest()));

        Assert.Equal(
            "Simulated registration persistence failure.",
            exception.Message);

        Assert.Equal(1, interceptor.Failures);

        Assert.False(await test.Db.Users
            .AsNoTracking()
            .AnyAsync(user =>
                user.NormalizedEmail == normalized));

        Assert.False(await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .AnyAsync(request =>
                request.NormalizedEmail == normalized));

        Assert.False(await test.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .AnyAsync(delivery =>
                delivery.Registration.NormalizedEmail == normalized));

        Assert.Null(scope.Db.Database.CurrentTransaction);
        Assert.Empty(scope.Db.ChangeTracker.Entries());

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await test.CreateService()
                .SubmitAsync(test.CreateRequest()));

        Assert.Equal(1, await test.Db.Users
            .CountAsync(user =>
                user.NormalizedEmail == normalized));

        Assert.Equal(1, await test.Db.PendingAccountRegistrations
            .CountAsync(request =>
                request.NormalizedEmail == normalized));

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(delivery =>
                delivery.Registration.NormalizedEmail == normalized));
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentConfirmation_CreatesOnlyOneWorkspace()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var userId = await test.Db.Users
            .Where(item => item.Email == test.Email)
            .Select(item => item.Id)
            .SingleAsync();

        var interceptor =
            new AccountRegistrationConfirmationConcurrencyInterceptor();

        await using var first =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        await using var second =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var firstTask = test.CreateConfirmation(
                first.Db, first.Users)
            .ConfirmAsync(request, timeout.Token);

        var secondTask = test.CreateConfirmation(
                second.Db, second.Users)
            .ConfirmAsync(request, timeout.Token);

        try
        {
            try
            {
                await interceptor.WaitUntilReadyAsync(
                    timeout.Token);

                Assert.Equal(2, interceptor.Arrivals);
                Assert.False(firstTask.IsCompleted);
                Assert.False(secondTask.IsCompleted);
            }
            finally
            {
                interceptor.Release();

                await Task.WhenAll(firstTask, secondTask);
            }

            var results = await Task.WhenAll(
                firstTask, secondTask);

            Assert.Single(results, result =>
                result ==
                    AccountRegistrationConfirmationStatus.Success);

            Assert.Single(results, result =>
                result ==
                    AccountRegistrationConfirmationStatus
                        .ConcurrentModification);

            var user = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Id == userId);

            Assert.True(user.EmailConfirmed);

            var membership =
                await test.Db.WorkspaceMemberships
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.UserId == userId);

            Assert.Equal(WorkspaceRole.Owner, membership.Role);

            var registration =
                await test.Db.PendingAccountRegistrations
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == request.RequestId);

            Assert.NotNull(registration.ConsumedAt);

            Assert.Equal(1, await test.Db.WorkspaceMemberships
                .CountAsync(item =>
                    item.WorkspaceId == membership.WorkspaceId));

            Assert.Null(first.Db.Database.CurrentTransaction);
            Assert.Null(second.Db.Database.CurrentTransaction);

            Assert.Empty(first.Db.ChangeTracker.Entries());
            Assert.Empty(second.Db.ChangeTracker.Entries());
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            var workspaceIds =
                await test.Db.WorkspaceMemberships
                    .Where(item => item.UserId == userId)
                    .Select(item => item.WorkspaceId)
                    .ToListAsync();

            await test.Db.WorkspaceMemberships
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            await test.Db.Workspaces
                .Where(item => workspaceIds.Contains(item.Id))
                .ExecuteDeleteAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendConfirmationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentResendAndConfirmation_ProduceConsistentState()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == confirmation.RequestId);

        var now = original.CreatedAt.AddMinutes(
            test.Settings.ResendCooldownMinutes);

        var interceptor =
            new AccountRegistrationConfirmationConcurrencyInterceptor();

        await using var confirmationScope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        await using var resendScope =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var confirmationTask = test.CreateConfirmation(
                confirmationScope.Db,
                confirmationScope.Users)
            .ConfirmAsync(confirmation, timeout.Token);

        var resendTask = test.CreateResend(
                now,
                resendScope.Db,
                resendScope.Users)
            .ResendAsync(
                new ResendRegistrationVerificationDto
                {
                    Email = test.Email
                },
                timeout.Token);

        try
        {
            try
            {
                await interceptor.WaitUntilReadyAsync(
                    timeout.Token);

                Assert.Equal(2, interceptor.Arrivals);

                Assert.False(confirmationTask.IsCompleted);
                Assert.False(resendTask.IsCompleted);
            }
            finally
            {
                interceptor.Release();

                await Task.WhenAll(
                    confirmationTask, resendTask);
            }

            Assert.Equal(
                AccountRegistrationResendStatus.Accepted,
                await resendTask);

            var confirmationResult = await confirmationTask;

            var user = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == original.UserId);

            var requests =
                await test.Db.PendingAccountRegistrations
                    .AsNoTracking()
                    .Where(item =>
                        item.UserId == original.UserId)
                    .ToListAsync();

            var previous = Assert.Single(requests,
                item => item.Id == original.Id);

            var deliveries =
                await test.Db.AccountRegistrationDeliveries
                    .AsNoTracking()
                    .Where(item =>
                        item.Registration.UserId == original.UserId)
                    .ToListAsync();

            var previousDelivery = Assert.Single(
                deliveries,
                item => item.RegistrationId == original.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Cancelled,
                previousDelivery.Status);

            Assert.Null(previousDelivery.ProtectedToken);

            if (confirmationResult ==
                AccountRegistrationConfirmationStatus.Success)
            {
                Assert.True(user.EmailConfirmed);

                Assert.Single(requests);
                Assert.Single(deliveries);

                Assert.NotNull(previous.ConsumedAt);
                Assert.Null(previous.CancelledAt);

                var membership =
                    await test.Db.WorkspaceMemberships
                        .AsNoTracking()
                        .SingleAsync(item =>
                            item.UserId == user.Id);

                Assert.Equal(
                    WorkspaceRole.Owner, membership.Role);
            }
            else
            {
                Assert.Equal(
                    AccountRegistrationConfirmationStatus
                        .ConcurrentModification,
                    confirmationResult);

                Assert.False(user.EmailConfirmed);

                Assert.Equal(2, requests.Count);
                Assert.Equal(2, deliveries.Count);

                Assert.NotNull(previous.CancelledAt);
                Assert.Null(previous.ConsumedAt);

                var replacement = Assert.Single(requests,
                    item =>
                        item.CancelledAt == null &&
                        item.ConsumedAt == null);

                Assert.NotEqual(
                    original.TokenHash,
                    replacement.TokenHash);

                var nextDelivery = Assert.Single(
                    deliveries,
                    item =>
                        item.RegistrationId == replacement.Id);

                Assert.Equal(
                    AccountRegistrationDeliveryStatus.Pending,
                    nextDelivery.Status);

                Assert.NotNull(nextDelivery.ProtectedToken);

                Assert.False(await test.Db.WorkspaceMemberships
                    .AnyAsync(item => item.UserId == user.Id));
            }

            Assert.Equal(
                AccountRegistrationConfirmationStatus.InvalidVerification,
                await test.CreateConfirmation()
                    .ConfirmAsync(confirmation));

            Assert.Null(
                confirmationScope.Db.Database.CurrentTransaction);

            Assert.Null(
                resendScope.Db.Database.CurrentTransaction);
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            var workspaceIds =
                await test.Db.WorkspaceMemberships
                    .Where(item =>
                        item.UserId == original.UserId)
                    .Select(item => item.WorkspaceId)
                    .ToListAsync();

            await test.Db.WorkspaceMemberships
                .Where(item =>
                    item.UserId == original.UserId)
                .ExecuteDeleteAsync();

            await test.Db.Workspaces
                .Where(item =>
                    workspaceIds.Contains(item.Id))
                .ExecuteDeleteAsync();
        }
    }
}

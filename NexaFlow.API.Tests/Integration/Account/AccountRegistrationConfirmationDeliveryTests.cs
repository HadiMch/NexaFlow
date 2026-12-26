using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationDeliveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Confirmation_CancelsOutstandingDelivery(
        bool processing)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var userId = await test.Db.Users
            .Where(item => item.Email == test.Email)
            .Select(item => item.Id)
            .SingleAsync();

        var delivery =
            await test.Db.AccountRegistrationDeliveries
                .SingleAsync(item =>
                    item.RegistrationId == request.RequestId);

        var previousLease = Guid.NewGuid();

        if (processing)
        {
            delivery.Status =
                AccountRegistrationDeliveryStatus.Processing;

            delivery.AttemptCount = 1;
            delivery.LastAttemptAt = DateTime.UtcNow;
            delivery.LeaseId = previousLease;

            delivery.LeaseExpiresAt =
                delivery.LastAttemptAt.Value.AddMinutes(3);

            delivery.ConcurrencyStamp = Guid.NewGuid();

            await test.Db.SaveChangesAsync();
        }

        var originalStamp = delivery.ConcurrencyStamp;
        var originalAttempts = delivery.AttemptCount;

        test.Db.ChangeTracker.Clear();

        try
        {
            Assert.Equal(
                AccountRegistrationConfirmationStatus.Success,
                await test.CreateConfirmation()
                    .ConfirmAsync(request));

            var stored =
                await test.Db.AccountRegistrationDeliveries
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == delivery.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Cancelled,
                stored.Status);

            Assert.Null(stored.ProtectedToken);
            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);

            Assert.NotNull(stored.CancelledAt);
            Assert.Null(stored.DeliveredAt);

            Assert.Equal(
                originalAttempts, stored.AttemptCount);

            Assert.NotEqual(
                originalStamp, stored.ConcurrencyStamp);

            var completion =
                new AccountRegistrationDeliveryCompletionService(
                    test.Db, TimeProvider.System);

            Assert.False(await completion.CompleteAsync(
                delivery.Id, previousLease));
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

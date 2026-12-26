using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AlreadyRegisteredNotificationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentDuplicateRequests_EnqueueOnlyOneNotification()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await test.CreateService()
                .SubmitAsync(test.CreateRequest()));

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        user.EmailConfirmed = true;
        user.IsActive = true;

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        try
        {
            var requests = Enumerable.Range(0, 8)
                .Select(async index =>
                {
                    using var scope =
                        test.CreateIndependentScope();

                    var request = test.CreateRequest();

                    if (index % 2 == 0)
                    {
                        request.Email =
                            request.Email.ToUpperInvariant();
                    }

                    return await test.CreateService(scope)
                        .SubmitAsync(request);
                });

            var results = await Task.WhenAll(requests);

            Assert.All(results, result =>
                Assert.Equal(
                    AccountRegistrationSubmissionStatus.Accepted,
                    result));

            var notifications = await test.Db
                .AccountSecurityNotifications
                .AsNoTracking()
                .Where(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered)
                .ToListAsync();

            Assert.Single(notifications);

            Assert.Equal(
                user.Email,
                notifications[0].RecipientEmail);
        }
        finally
        {
            await test.Db.AccountSecurityNotifications
                .Where(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered)
                .ExecuteDeleteAsync();
        }
    }
}
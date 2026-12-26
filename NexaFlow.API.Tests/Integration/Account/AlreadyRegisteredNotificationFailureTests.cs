using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AlreadyRegisteredNotificationFailureTests
{
    [Fact]
    public async Task NotificationFailure_PreservesGenericAcceptanceAndAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            $"registration-notification-{Guid.NewGuid():N}");

        using var scope = fixture.CreateIndependentScope();

        var services = scope.ServiceProvider;

        var db = Microsoft.Extensions.DependencyInjection
            .ServiceProviderServiceExtensions
            .GetRequiredService<NexaFlow.API.Data.AppDbContext>(
                services);

        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();
        request.Email = user.Email!;

        await db.Users
            .Where(item => item.Id == user.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.IsActive, true)
                .SetProperty(item => item.EmailConfirmed, true));

        var before = await db.Users.AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        var users = Microsoft.Extensions.DependencyInjection
            .ServiceProviderServiceExtensions
            .GetRequiredService<Microsoft.AspNetCore.Identity
                .UserManager<ApplicationUser>>(services);

        var service = test.CreateService(db, users);

        try
        {
            fixture.NotificationFailure.Arm(user.Id);

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(request));

            Assert.False(await db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered));

            Assert.Null(db.Database.CurrentTransaction);
            Assert.False(db.ChangeTracker.HasChanges());

            var after = await db.Users.AsNoTracking()
                .SingleAsync(item => item.Id == user.Id);

            Assert.Equal(before.PasswordHash, after.PasswordHash);
            Assert.Equal(before.SecurityStamp, after.SecurityStamp);
            Assert.Equal(before.Email, after.Email);
            Assert.Equal(before.IsActive, after.IsActive);
            Assert.Equal(before.EmailConfirmed, after.EmailConfirmed);

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(request));

            Assert.Equal(1, await db.AccountSecurityNotifications
                .CountAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered));
        }
        finally
        {
            fixture.NotificationFailure.Disarm();

            db.ChangeTracker.Clear();

            await db.AccountSecurityNotifications
                .Where(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered)
                .ExecuteDeleteAsync();
        }
    }
}
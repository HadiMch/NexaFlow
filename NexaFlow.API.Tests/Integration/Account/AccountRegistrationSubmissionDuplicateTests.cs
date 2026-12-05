using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionDuplicateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DuplicateRegistration_DoesNotModifyExistingAccount(
        bool confirmed)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();

        var service = test.CreateService();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await service.SubmitAsync(request));

        var original = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        original.EmailConfirmed = confirmed;

        await test.Db.SaveChangesAsync();

        var originalPasswordHash = original.PasswordHash;
        var originalStamp = original.SecurityStamp;

        test.Db.ChangeTracker.Clear();

        var originalRegistration =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == original.Id);

        request.Email = request.Email.ToUpperInvariant();
        request.Password = "Different-registration-password-456!";
        request.ConfirmPassword = request.Password;
        request.WorkspaceName = "Replacement workspace";

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await service.SubmitAsync(request));

        var users = await test.Db.Users
            .AsNoTracking()
            .Where(item =>
                item.NormalizedEmail ==
                    original.NormalizedEmail)
            .ToListAsync();

        var stored = Assert.Single(users);

        Assert.Equal(original.Id, stored.Id);
        Assert.Equal(confirmed, stored.EmailConfirmed);
        Assert.Equal(originalPasswordHash, stored.PasswordHash);
        Assert.Equal(originalStamp, stored.SecurityStamp);

        var registration = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item => item.UserId == stored.Id)
                .ToListAsync());

        Assert.Equal(originalRegistration.Id, registration.Id);
        Assert.Equal(originalRegistration.TokenHash,
            registration.TokenHash);

        Assert.Equal(originalRegistration.WorkspaceName,
            registration.WorkspaceName);

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(item =>
                item.RegistrationId == registration.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}

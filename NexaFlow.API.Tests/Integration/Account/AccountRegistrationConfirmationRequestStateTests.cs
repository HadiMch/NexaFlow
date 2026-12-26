using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationRequestStateTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("future-created")]
    [InlineData("security-stamp")]
    public async Task InvalidRequestState_CannotConfirmAccount(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var registration =
            await test.Db.PendingAccountRegistrations
                .SingleAsync(item =>
                    item.Id == request.RequestId);

        var currentTime = DateTime.UtcNow;

        var now = new DateTime(
            currentTime.Ticks - currentTime.Ticks % 10,
            DateTimeKind.Utc);

        switch (reason)
        {
            case "expired":
                registration.CreatedAt = now.AddMinutes(-31);
                registration.ExpiresAt = now.AddMinutes(-1);
                break;

            case "consumed":
                registration.ConsumedAt = now;
                break;

            case "cancelled":
                registration.CancelledAt = now;
                break;

            case "future-created":
                registration.CreatedAt = now.AddMinutes(5);
                registration.ExpiresAt = now.AddMinutes(35);
                break;

            case "security-stamp":
                registration.SecurityStamp =
                    Guid.NewGuid().ToString();
                break;
        }

        registration.ConcurrencyStamp = Guid.NewGuid();

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        Assert.Equal(
            AccountRegistrationConfirmationStatus.InvalidVerification,
            await test.CreateConfirmation()
                .ConfirmAsync(request));

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        var stored = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.RequestId);

        Assert.Equal(registration.ConsumedAt, stored.ConsumedAt);
        Assert.Equal(registration.CancelledAt, stored.CancelledAt);
        Assert.Equal(
            registration.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}

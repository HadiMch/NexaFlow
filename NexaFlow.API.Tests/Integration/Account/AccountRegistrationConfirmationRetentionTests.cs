using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationRetentionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task RetentionExpired_RejectsEvenUnexpiredToken(
        int secondsAfterDeadline)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var deadline = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours);

        Assert.Equal(
            AccountRegistrationResendStatus.Accepted,
            await test.CreateResend(deadline.AddMinutes(-5))
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    }));

        var registration = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.ConsumedAt == null &&
                item.CancelledAt == null);

        var delivery = await test.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.RegistrationId == registration.Id);

        Assert.True(test.Protector.TryUnprotect(
            registration.Id,
            delivery.ProtectedToken,
            out var token));

        var now = deadline.AddSeconds(secondsAfterDeadline);

        Assert.True(registration.ExpiresAt > now);

        var result = await test.CreateConfirmation(now: now)
            .ConfirmAsync(
                new ConfirmRegistrationRequestDto
                {
                    RequestId = registration.Id,
                    Token = token,
                    Password = test.CreateRequest().Password
                });

        Assert.Equal(
            AccountRegistrationConfirmationStatus.InvalidVerification,
            result);

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Id == user.Id &&
                    item.EmailConfirmed));

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        var stored = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Id == registration.Id);

        Assert.Null(stored.ConsumedAt);
    }
}

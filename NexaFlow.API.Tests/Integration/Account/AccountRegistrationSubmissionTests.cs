using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionTests
{
    [Fact]
    public async Task ValidRegistration_PersistsAccountRequestAndDelivery()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();

        var result = await test.CreateService()
            .SubmitAsync(request);

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            result);

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == request.Email);

        Assert.False(user.EmailConfirmed);
        Assert.True(user.IsActive);
        Assert.True(user.LockoutEnabled);

        Assert.Equal(user.Email, user.UserName);
        Assert.Equal(
            test.Users.NormalizeEmail(request.Email),
            user.NormalizedEmail);

        Assert.False(string.IsNullOrWhiteSpace(user.SecurityStamp));
        Assert.False(string.IsNullOrWhiteSpace(user.PasswordHash));
        Assert.NotEqual(request.Password, user.PasswordHash);

        Assert.True(await test.Users.CheckPasswordAsync(
            user, request.Password));

        var registration = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(user.Email, registration.Email);
        Assert.Equal(user.NormalizedEmail, registration.NormalizedEmail);
        Assert.Equal(user.SecurityStamp, registration.SecurityStamp);
        Assert.Equal(request.WorkspaceName, registration.WorkspaceName);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        Assert.Equal(
            registration.CreatedAt.AddMinutes(
                test.Settings.VerificationExpirationMinutes),
            registration.ExpiresAt);

        var delivery = await test.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item =>
                item.RegistrationId == registration.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            delivery.Status);

        Assert.Equal(0, delivery.AttemptCount);
        Assert.Null(delivery.LeaseId);
        Assert.Null(delivery.LeaseExpiresAt);

        Assert.False(string.IsNullOrWhiteSpace(
            delivery.ProtectedToken));

        Assert.True(test.Protector.TryUnprotect(
            registration.Id,
            delivery.ProtectedToken,
            out var token));

        Assert.True(test.Tokens.MatchesToken(
            token, registration.TokenHash));

        Assert.NotEqual(token, registration.TokenHash);
        Assert.NotEqual(token, delivery.ProtectedToken);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}

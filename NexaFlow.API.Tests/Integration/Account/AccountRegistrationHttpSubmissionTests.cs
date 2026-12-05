using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpSubmissionTests
{
    [Fact]
    public async Task ValidRegistration_CreatesUnverifiedAccount()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                test.CreateRequest());

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        var body =
            await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "If the account is eligible",
            body);

        Assert.DoesNotContain(
            AccountRegistrationHttpTestHelper.Password,
            body);

        Assert.DoesNotContain(test.Email, body);

        Assert.False(
            response.Headers.Contains("Set-Cookie"));

        var user = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Email == test.Email);

        Assert.True(user.IsActive);
        Assert.False(user.EmailConfirmed);
        Assert.Null(user.LastLoginAt);
        Assert.NotNull(user.PasswordHash);

        Assert.NotEqual(
            AccountRegistrationHttpTestHelper.Password,
            user.PasswordHash);

        var registration =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id);

        Assert.Null(registration.ConsumedAt);
        Assert.Null(registration.CancelledAt);

        var delivery =
            await fixture.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == registration.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            delivery.Status);

        Assert.NotNull(delivery.ProtectedToken);

        Assert.DoesNotContain(
            registration.TokenHash, body);

        Assert.DoesNotContain(
            delivery.ProtectedToken, body);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

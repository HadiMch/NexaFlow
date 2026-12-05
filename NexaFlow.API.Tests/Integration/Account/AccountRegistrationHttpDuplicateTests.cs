using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpDuplicateTests
{
    [Fact]
    public async Task DuplicateRegistration_PreservesOriginalAccount()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var csrf = await fixture.GetCsrfAsync();

        using var first =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                test.CreateRequest());

        Assert.Equal(
            HttpStatusCode.Accepted,
            first.StatusCode);

        var original = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Email == test.Email);

        var duplicate = test.CreateRequest();

        duplicate.Password =
            "Different-synthetic-password-456!";

        duplicate.ConfirmPassword =
            duplicate.Password;

        duplicate.WorkspaceName =
            "Unrelated replacement workspace";

        using var second =
            await fixture.PostWithCsrfAsync(
                AccountRegistrationHttpTestHelper.RegisterEndpoint,
                csrf,
                duplicate);

        Assert.Equal(
            HttpStatusCode.Accepted,
            second.StatusCode);

        Assert.Equal(
            await first.Content.ReadAsStringAsync(),
            await second.Content.ReadAsStringAsync());

        var stored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Email == test.Email);

        Assert.Equal(original.Id, stored.Id);

        Assert.Equal(
            original.PasswordHash,
            stored.PasswordHash);

        Assert.Equal(
            original.SecurityStamp,
            stored.SecurityStamp);

        var registration =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == stored.Id);

        Assert.Equal(
            "HTTP registration workspace",
            registration.WorkspaceName);

        Assert.Equal(
            1,
            await fixture.Db.AccountRegistrationDeliveries
                .CountAsync(item =>
                    item.RegistrationId == registration.Id));

        Assert.False(stored.EmailConfirmed);
    }
}

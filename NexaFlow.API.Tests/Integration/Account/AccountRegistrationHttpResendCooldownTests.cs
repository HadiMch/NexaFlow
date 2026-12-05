using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpResendCooldownTests
{
    [Fact]
    public async Task ImmediateResend_PreservesOriginalVerification()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ResendEndpoint,
            csrf,
            new { Email = test.Email });

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        var stored =
            await fixture.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == original.Id);

        Assert.Equal(
            original.TokenHash,
            stored.TokenHash);

        Assert.Equal(
            original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            1,
            await fixture.Db.PendingAccountRegistrations
                .CountAsync(item =>
                    item.UserId == original.UserId));

        Assert.Equal(
            1,
            await fixture.Db.AccountRegistrationDeliveries
                .CountAsync(item =>
                    item.RegistrationId == original.Id));
    }
}

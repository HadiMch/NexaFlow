using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeDeliveryValidationTests
{
    [Theory]
    [InlineData("current", true)]
    [InlineData("cancelled", false)]
    [InlineData("consumed", false)]
    [InlineData("expired", false)]
    [InlineData("stamp", false)]
    [InlineData("inactive", false)]
    [InlineData("unconfirmed", false)]
    [InlineData("token", false)]
    [InlineData("replacement", false)]
    [InlineData("missing", false)]
    public async Task DeliveryRequiresCurrentVerification(
        string scenario,
        bool expected)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-delivery-validation");

        var stamp = user.SecurityStamp!;
        var request = CreateRequest(user);

        if (scenario == "expired")
        {
            request.CreatedAt = DateTime.UtcNow.AddHours(-2);
            request.ExpiresAt = DateTime.UtcNow.AddHours(-1);
        }

        if (scenario != "missing")
        {
            fixture.Db.PendingEmailChanges.Add(request);
            await fixture.Db.SaveChangesAsync();
        }

        switch (scenario)
        {
            case "cancelled":
                request.CancelledAt = DateTime.UtcNow;
                break;

            case "consumed":
                request.ConsumedAt = DateTime.UtcNow;
                break;

            case "stamp":
                user.SecurityStamp = Guid.NewGuid().ToString();
                break;

            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            case "replacement":
                var store = new PendingEmailChangeStore(
                    fixture.Db, TimeProvider.System);

                Assert.True(await store.ReplaceForAccountAsync(
                    CreateRequest(user), stamp));
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        if (scenario == "token")
        {
            request.TokenHash = new string('B', 64);
        }

        var validator = new AccountVerificationDeliveryValidator(
            fixture.Db, TimeProvider.System);

        Assert.Equal(expected,
            await validator.CanDeliverEmailChangeAsync(
                request, stamp));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

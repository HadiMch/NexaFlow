using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetDeliveryValidationTests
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
            "reset-delivery-validation");

        var stamp = user.SecurityStamp!;

        var request = CreateRequest(
            user,
            scenario == "expired"
                ? DateTime.UtcNow.AddHours(-1)
                : DateTime.UtcNow);

        if (scenario != "missing")
        {
            fixture.Db.PendingPasswordResets.Add(request);
            await fixture.Db.SaveChangesAsync();
        }

        switch (scenario)
        {
            case "cancelled":
                request.CancelledAt = request.CreatedAt.AddSeconds(1);
                break;

            case "consumed":
                request.ConsumedAt = request.CreatedAt.AddSeconds(1);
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
                var store = new PendingPasswordResetStore(
                    fixture.Db, TimeProvider.System);

                Assert.True(await store.ReplaceAsync(
                    CreateRequest(user)));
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
            await validator.CanDeliverPasswordResetAsync(
                request, stamp));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

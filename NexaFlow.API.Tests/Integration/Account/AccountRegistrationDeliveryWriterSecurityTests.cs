using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountRegistrationDeliveryWriterSecurityTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("future")]
    [InlineData("empty-id")]
    [InlineData("missing-user")]
    [InlineData("missing-email")]
    [InlineData("missing-normalized-email")]
    [InlineData("missing-stamp")]
    public async Task IneligibleRegistration_IsRejected(string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-ineligible");
        var registration = CreateRequest(user);

        var helper = new AccountRegistrationDeliveryWriterTestHelper();
        var token = helper.AssignToken(registration);

        switch (scenario)
        {
            case "expired":
                registration.CreatedAt = DateTime.UtcNow.AddHours(-2);
                registration.ExpiresAt = DateTime.UtcNow.AddHours(-1);
                break;

            case "consumed":
                registration.ConsumedAt = registration.CreatedAt;
                break;

            case "cancelled":
                registration.CancelledAt = registration.CreatedAt;
                break;

            case "future":
                registration.CreatedAt = DateTime.UtcNow.AddHours(1);
                registration.ExpiresAt =
                    registration.CreatedAt.AddMinutes(30);
                break;

            case "empty-id":
                registration.Id = Guid.Empty;
                break;

            case "missing-user":
                registration.UserId = "";
                break;

            case "missing-email":
                registration.Email = "";
                break;

            case "missing-normalized-email":
                registration.NormalizedEmail = "";
                break;

            case "missing-stamp":
                registration.SecurityStamp = "";
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        Assert.Throws<InvalidOperationException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(registration, token));

        Assert.Empty(fixture.Db.ChangeTracker
            .Entries<AccountRegistrationDelivery>());

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidOrMismatchedToken_IsRejected(bool malformed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-token-rejection");
        var registration = CreateRequest(user);

        var helper = new AccountRegistrationDeliveryWriterTestHelper();

        helper.AssignToken(registration);

        var token = malformed
            ? "invalid"
            : helper.Tokens.GenerateToken();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        Assert.Throws<ArgumentException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(registration, token));

        Assert.Empty(fixture.Db.ChangeTracker
            .Entries<AccountRegistrationDelivery>());

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

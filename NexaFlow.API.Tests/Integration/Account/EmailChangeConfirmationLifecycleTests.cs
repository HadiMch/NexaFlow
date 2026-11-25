using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationLifecycleTests
{
    [Fact]
    public async Task ExpiredRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-expired");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var now = DateTime.UtcNow;

        verification.Request.CreatedAt =
            now.AddHours(-2);

        verification.Request.ExpiresAt =
            now.AddHours(-1);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task RequestAtExactExpirationTime_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-expiry-boundary");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var clock = new FixedTimeProvider(
            new DateTimeOffset(
                verification.Request.ExpiresAt,
                TimeSpan.Zero));

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture, clock);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task RequestImmediatelyBeforeExpiration_IsAccepted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-before-expiry");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var clock = new FixedTimeProvider(
            new DateTimeOffset(
                verification.Request.ExpiresAt.AddTicks(-1),
                TimeSpan.Zero));

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture, clock);

        Assert.True(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task FutureDatedRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-future");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var now = DateTime.UtcNow;

        verification.Request.CreatedAt =
            now.AddMinutes(5);

        verification.Request.ExpiresAt =
            now.AddMinutes(35);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task CancelledRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-cancelled");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        verification.Request.CancelledAt =
            DateTime.UtcNow;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task ConsumedRequest_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-consumed");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        verification.Request.ConsumedAt =
            DateTime.UtcNow;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return utcNow;
        }
    }
}
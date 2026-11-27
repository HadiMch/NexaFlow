using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class VerificationDeliverySafetyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingSecurityStamp_PreventsDelivery(
        bool passwordReset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-delivery-missing-stamp");

        var (email, reset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        var validator = new AccountVerificationDeliveryValidator(
            fixture.Db, TimeProvider.System);

        var result = passwordReset
            ? await validator.CanDeliverPasswordResetAsync(
                reset, "")
            : await validator.CanDeliverEmailChangeAsync(
                email, "");

        Assert.False(result);
        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PreCancelledValidation_IsRejected(
        bool passwordReset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-delivery-pre-cancelled");

        var (email, reset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        var validator = new AccountVerificationDeliveryValidator(
            fixture.Db, TimeProvider.System);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => passwordReset
                ? validator.CanDeliverPasswordResetAsync(
                    reset,
                    user.SecurityStamp!,
                    cancellation.Token)
                : validator.CanDeliverEmailChangeAsync(
                    email,
                    user.SecurityStamp!,
                    cancellation.Token));
    }
}

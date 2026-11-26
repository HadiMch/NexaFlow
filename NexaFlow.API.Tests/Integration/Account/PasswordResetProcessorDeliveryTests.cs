using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorDeliveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedDelivery_CancelsPersistedRequest(
        bool cancelledDelivery)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-delivery");

        fixture.EmailSender.FailDelivery = !cancelledDelivery;
        fixture.EmailSender.CancelDelivery = cancelledDelivery;

        var result = await ProcessAsync(fixture, user.Email!);

        Assert.Equal(
            PasswordResetProcessingResult.DeliveryFailed,
            result);

        var request = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(request.CancelledAt);
        Assert.Null(request.ConsumedAt);
        Assert.True(request.CancelledAt >= request.CreatedAt);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task FailedDelivery_StillEnforcesCooldown()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-failure-cooldown");

        fixture.EmailSender.FailDelivery = true;

        Assert.Equal(
            PasswordResetProcessingResult.DeliveryFailed,
            await ProcessAsync(fixture, user.Email!));

        fixture.EmailSender.FailDelivery = false;

        Assert.Equal(
            PasswordResetProcessingResult.Throttled,
            await ProcessAsync(fixture, user.Email!));

        Assert.Empty(fixture.EmailSender.Messages);

        var request = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(request.CancelledAt);
    }

    [Fact]
    public async Task CancelledOperation_DoesNotCreateRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-cancelled");

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ProcessAsync(
                fixture,
                user.Email!,
                cancellationToken: cancellation.Token));

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));
    }
}

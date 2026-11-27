using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .VerificationDeliveryRaceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorDeliveryRaceTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("stamp")]
    public async Task AccountChangedBeforeValidation_SuppressesEmail(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-delivery-account-race");

        var userId = user.Id;
        var originalEmail = user.Email;

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var processor = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestProcessor>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = fixture.VerificationDeliveryConcurrency;
        var gate = interceptor.Arm();

        var processing = processor.ProcessAsync(
            new PasswordResetQueueItem(
                user.Email!,
                DateTimeOffset.UtcNow),
            timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(processing.IsCompleted);

            Assert.True(await fixture.Db.PendingPasswordResets
                .AsNoTracking()
                .AnyAsync(item => item.UserId == userId));

            await MutateAccountAsync(
                fixture,
                userId,
                scenario,
                timeout.Token);
        }
        finally
        {
            interceptor.Disarm();
            await processing;
        }

        Assert.Equal(
            PasswordResetProcessingResult.AccountChanged,
            await processing);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == userId);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        var account = await fixture.ReloadUserAsync(userId);

        Assert.Equal(originalEmail, account.Email);

        Assert.Empty(fixture.EmailSender.Messages);
        Assert.Null(db.Database.CurrentTransaction);
    }
}

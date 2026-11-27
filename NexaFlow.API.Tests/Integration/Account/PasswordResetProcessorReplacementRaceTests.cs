using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorReplacementRaceTests
{
    [Fact]
    public async Task ReplacedRequest_IsNotDeliveredOrAllowedToCancelReplacement()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-delivery-replacement-race");

        using var scope = fixture.CreateIndependentScope();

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

        PendingPasswordReset? replacement = null;

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(processing.IsCompleted);

            replacement =
                PasswordResetPersistenceTestHelper.CreateRequest(user);

            var store = new PendingPasswordResetStore(
                fixture.Db, TimeProvider.System);

            // Deliberately bypass issuance throttling to simulate
            // a replacement through the low-level persistence path.
            Assert.True(await store.ReplaceAsync(
                replacement,
                timeout.Token));
        }
        finally
        {
            interceptor.Disarm();
            await processing;
        }

        Assert.Equal(
            PasswordResetProcessingResult.AccountChanged,
            await processing);

        Assert.NotNull(replacement);

        var requests = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        var previous = Assert.Single(
            requests, item => item.Id != replacement.Id);

        Assert.NotNull(previous.CancelledAt);
        Assert.Null(previous.ConsumedAt);

        var current = Assert.Single(
            requests, item => item.Id == replacement.Id);

        Assert.Null(current.CancelledAt);
        Assert.Null(current.ConsumedAt);

        Assert.Equal(replacement.ConcurrencyStamp,
            current.ConcurrencyStamp);

        Assert.Equal(replacement.TokenHash, current.TokenHash);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

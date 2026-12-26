using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationDeliveryBatchProcessorTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledConfiguration_DoesNotCreateScope(
        bool deliveryEnabled,
        bool registrationEnabled)
    {
        var scopes = new RejectingScopeFactory();

        var processor = new AccountRegistrationDeliveryBatchProcessor(
            scopes,
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = deliveryEnabled
                }),
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = registrationEnabled
                }));

        Assert.Equal(0, await processor.ProcessBatchAsync());
        Assert.Equal(0, scopes.Calls);
    }

    [Fact]
    public async Task CancelledOperation_DoesNotCreateScope()
    {
        var scopes = new RejectingScopeFactory();

        var processor = new AccountRegistrationDeliveryBatchProcessor(
            scopes,
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = true
                }),
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = true
                }));

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            processor.ProcessBatchAsync(cancellation.Token));

        Assert.Equal(0, scopes.Calls);
    }

    private sealed class RejectingScopeFactory : IServiceScopeFactory
    {
        public int Calls { get; private set; }

        public IServiceScope CreateScope()
        {
            Calls++;

            throw new InvalidOperationException(
                "A disabled operation must not create a scope.");
        }
    }
}

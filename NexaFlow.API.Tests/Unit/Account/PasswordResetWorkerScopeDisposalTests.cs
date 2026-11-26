using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetWorkerScopeDisposalTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProcessingScope_IsDisposedAfterEachRequest(
        bool firstRequestFails)
    {
        var queue = new PasswordResetRequestQueue(2);

        var created = 0;
        var disposed = 0;

        var secondDisposed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddScoped<IPasswordResetRequestProcessor>(_ =>
        {
            var index = Interlocked.Increment(ref created);

            return new DisposableProcessor(
                () =>
                {
                    if (index == 1 && firstRequestFails)
                    {
                        throw new InvalidOperationException(
                            "Synthetic processing failure.");
                    }

                    if (index == 2)
                    {
                        Assert.Equal(1, Volatile.Read(ref disposed));
                    }

                    return PasswordResetProcessingResult.EmailSent;
                },
                () =>
                {
                    if (Interlocked.Increment(ref disposed) == 2)
                    {
                        secondDisposed.TrySetResult();
                    }
                });
        });

        await using var provider =
            services.BuildServiceProvider();

        using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: true);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        Assert.True(queue.TryEnqueue(
            new PasswordResetQueueItem(
                "first@example.com",
                DateTimeOffset.UtcNow)));

        Assert.True(queue.TryEnqueue(
            new PasswordResetQueueItem(
                "second@example.com",
                DateTimeOffset.UtcNow)));

        await worker.StartAsync(timeout.Token);

        await secondDisposed.Task.WaitAsync(timeout.Token);

        await worker.StopAsync(timeout.Token);

        Assert.Equal(2, created);
        Assert.Equal(2, disposed);
    }

    private sealed class DisposableProcessor(
        Func<PasswordResetProcessingResult> handler,
        Action onDispose)
        : IPasswordResetRequestProcessor, IAsyncDisposable
    {
        public Task<PasswordResetProcessingResult> ProcessAsync(
            PasswordResetQueueItem item,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(handler());
        }

        public ValueTask DisposeAsync()
        {
            onDispose();

            return ValueTask.CompletedTask;
        }
    }
}

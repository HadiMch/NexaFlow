using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class PasswordResetWorkerIsolationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedRequest_DoesNotPreventNextRequest(
        bool cancellationFailure)
    {
        var queue = new PasswordResetRequestQueue(2);

        var completed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var attempts = 0;
        var scopes = 0;

        var services = new ServiceCollection();

        services.AddScoped<IPasswordResetRequestProcessor>(_ =>
        {
            Interlocked.Increment(ref scopes);

            return new PasswordResetWorkerTestProcessor((_, _) =>
            {
                if (Interlocked.Increment(ref attempts) == 1)
                {
                    if (cancellationFailure)
                    {
                        throw new OperationCanceledException();
                    }

                    throw new InvalidOperationException(
                        "Synthetic processing failure.");
                }

                completed.TrySetResult();

                return Task.FromResult(
                    PasswordResetProcessingResult.EmailSent);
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

        await completed.Task.WaitAsync(timeout.Token);

        await worker.StopAsync(timeout.Token);

        Assert.Equal(2, attempts);
        Assert.Equal(2, scopes);
    }

}

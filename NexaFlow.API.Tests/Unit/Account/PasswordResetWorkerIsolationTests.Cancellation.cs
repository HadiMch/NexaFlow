using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class PasswordResetWorkerIsolationTests
{
    [Fact]
    public async Task Shutdown_CancelsActiveProcessing()
    {
        var queue = new PasswordResetRequestQueue(1);

        var started = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var cancelled = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddScoped<IPasswordResetRequestProcessor>(_ =>
            new PasswordResetWorkerTestProcessor(
                async (_, cancellationToken) =>
                {
                    started.TrySetResult();

                    try
                    {
                        await Task.Delay(
                            Timeout.InfiniteTimeSpan,
                            cancellationToken);
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        cancelled.TrySetResult();
                        throw;
                    }

                    return PasswordResetProcessingResult.EmailSent;
                }));

        await using var provider =
            services.BuildServiceProvider();

        using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: true);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        Assert.True(queue.TryEnqueue(
            new PasswordResetQueueItem(
                "shutdown@example.com",
                DateTimeOffset.UtcNow)));

        await worker.StartAsync(timeout.Token);

        await started.Task.WaitAsync(timeout.Token);

        await worker.StopAsync(timeout.Token);

        await cancelled.Task.WaitAsync(timeout.Token);

        Assert.NotNull(worker.ExecuteTask);
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }
}

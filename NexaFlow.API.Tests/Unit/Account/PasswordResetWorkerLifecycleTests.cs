using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetWorkerLifecycleTests
{
    [Fact]
    public async Task DisabledWorker_DoesNotConsumeQueue()
    {
        var queue = new PasswordResetRequestQueue(2);

        var item = new PasswordResetQueueItem(
            "disabled@example.com",
            DateTimeOffset.UtcNow);

        Assert.True(queue.TryEnqueue(item));

        await using var provider =
            new ServiceCollection().BuildServiceProvider();

        using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: false);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        await worker.StartAsync(timeout.Token);

        Assert.NotNull(worker.ExecuteTask);
        await worker.ExecuteTask.WaitAsync(timeout.Token);

        Assert.Same(
            item,
            await queue.DequeueAsync(timeout.Token));

        await worker.StopAsync(timeout.Token);
    }

    [Fact]
    public async Task EnabledWorker_ProcessesQueuedRequest()
    {
        var queue = new PasswordResetRequestQueue(2);

        var completed =
            new TaskCompletionSource<PasswordResetQueueItem>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddScoped<IPasswordResetRequestProcessor>(_ =>
            new PasswordResetWorkerTestProcessor((item, _) =>
            {
                completed.TrySetResult(item);

                return Task.FromResult(
                    PasswordResetProcessingResult.EmailSent);
            }));

        await using var provider =
            services.BuildServiceProvider();

        using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: true);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var submitted = new PasswordResetQueueItem(
            "worker@example.com",
            DateTimeOffset.UtcNow);

        await worker.StartAsync(timeout.Token);

        Assert.True(queue.TryEnqueue(submitted));

        Assert.Same(
            submitted,
            await completed.Task.WaitAsync(timeout.Token));

        await worker.StopAsync(timeout.Token);
    }

    [Fact]
    public async Task IdleWorker_CanStop()
    {
        var queue = new PasswordResetRequestQueue(1);

        var processed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddScoped<IPasswordResetRequestProcessor>(_ =>
            new PasswordResetWorkerTestProcessor((_, _) =>
            {
                processed.TrySetResult();

                return Task.FromResult(
                    PasswordResetProcessingResult.EmailSent);
            }));

        await using var provider =
            services.BuildServiceProvider();

        using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: true);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        Assert.True(queue.TryEnqueue(
            new PasswordResetQueueItem(
                "idle-worker@example.com",
                DateTimeOffset.UtcNow)));

        await worker.StartAsync(timeout.Token);

        await processed.Task.WaitAsync(timeout.Token);

        await worker.StopAsync(timeout.Token);

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(timeout.Token);

        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }
}

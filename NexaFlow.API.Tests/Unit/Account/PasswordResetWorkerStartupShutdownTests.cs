using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetWorkerStartupShutdownTests
{
    [Fact]
    public async Task ImmediateShutdown_DoesNotFaultOrHang()
    {
        await using var provider =
            new ServiceCollection().BuildServiceProvider();

        for (var index = 0; index < 20; index++)
        {
            var queue = new PasswordResetRequestQueue(1);

            using var worker = PasswordResetWorkerTestHelper.CreateWorker(queue, provider, enabled: true);

            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(5));

            await worker.StartAsync(timeout.Token);
            await worker.StopAsync(timeout.Token);

            Assert.NotNull(worker.ExecuteTask);

            try
            {
                await worker.ExecuteTask.WaitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
                when (worker.ExecuteTask.IsCanceled &&
                      !timeout.IsCancellationRequested)
            {
                // Cancellation before execution starts is valid.
            }

            Assert.False(timeout.IsCancellationRequested);
            Assert.True(worker.ExecuteTask.IsCompleted);
            Assert.False(worker.ExecuteTask.IsFaulted);
        }
    }
}

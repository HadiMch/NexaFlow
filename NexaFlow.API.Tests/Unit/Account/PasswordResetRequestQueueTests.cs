using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetRequestQueueTests
{
    [Fact]
    public async Task EnqueuedItem_CanBeRetrieved()
    {
        var queue = new PasswordResetRequestQueue(2);
        var item = CreateItem();

        Assert.True(queue.TryEnqueue(item));

        Assert.Same(item, await queue.DequeueAsync());
    }

    [Fact]
    public async Task Queue_PreservesSubmissionOrder()
    {
        var queue = new PasswordResetRequestQueue(2);

        var first = CreateItem("first@example.com");
        var second = CreateItem("second@example.com");

        Assert.True(queue.TryEnqueue(first));
        Assert.True(queue.TryEnqueue(second));

        Assert.Same(first, await queue.DequeueAsync());
        Assert.Same(second, await queue.DequeueAsync());
    }

    [Fact]
    public async Task FullQueue_RejectsAdditionalSubmission()
    {
        var queue = new PasswordResetRequestQueue(1);

        var first = CreateItem();
        var rejected = CreateItem();

        Assert.True(queue.TryEnqueue(first));
        Assert.False(queue.TryEnqueue(rejected));

        Assert.Same(first, await queue.DequeueAsync());
    }

    [Fact]
    public async Task Dequeue_ReleasesQueueCapacity()
    {
        var queue = new PasswordResetRequestQueue(1);

        Assert.True(queue.TryEnqueue(CreateItem()));
        Assert.False(queue.TryEnqueue(CreateItem()));

        await queue.DequeueAsync();

        Assert.True(queue.TryEnqueue(CreateItem()));
    }

    [Fact]
    public async Task EmptyQueue_WaitsForSubmission()
    {
        var queue = new PasswordResetRequestQueue(1);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var pending = queue.DequeueAsync(timeout.Token).AsTask();

        Assert.False(pending.IsCompleted);

        var item = CreateItem();

        Assert.True(queue.TryEnqueue(item));

        Assert.Same(item, await pending);
    }

    [Fact]
    public async Task PendingDequeue_ObservesCancellation()
    {
        var queue = new PasswordResetRequestQueue(1);

        using var cancellation = new CancellationTokenSource();

        var pending = queue
            .DequeueAsync(cancellation.Token)
            .AsTask();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await pending);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1025)]
    public void InvalidCapacity_IsRejected(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new PasswordResetRequestQueue(capacity));
    }

    [Fact]
    public void NullItem_IsRejected()
    {
        var queue = new PasswordResetRequestQueue(1);

        Assert.Throws<ArgumentNullException>(
            () => queue.TryEnqueue(null!));
    }

    private static PasswordResetQueueItem CreateItem(
        string email = "recovery@example.com") =>
        new(email, DateTimeOffset.UtcNow);
}

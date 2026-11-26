using System.Threading.Channels;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetRequestQueue
{
    public const int DefaultCapacity = 128;

    private readonly Channel<PasswordResetQueueItem> channel;

    public PasswordResetRequestQueue()
        : this(DefaultCapacity)
    {
    }

    public PasswordResetRequestQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(
            capacity, 1);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            capacity, 1024);

        channel = Channel.CreateBounded<PasswordResetQueueItem>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
    }

    public bool TryEnqueue(PasswordResetQueueItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return channel.Writer.TryWrite(item);
    }

    public ValueTask<PasswordResetQueueItem> DequeueAsync(
        CancellationToken cancellationToken = default)
    {
        return channel.Reader.ReadAsync(cancellationToken);
    }
}

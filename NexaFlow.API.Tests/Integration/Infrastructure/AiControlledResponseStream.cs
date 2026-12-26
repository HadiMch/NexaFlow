using System.Text;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

internal sealed class AiControlledResponseStream(
    string initialContent,
    string finalContent) : Stream
{
    private readonly MemoryStream initial =
        new(Encoding.UTF8.GetBytes(initialContent));

    private readonly MemoryStream final =
        new(Encoding.UTF8.GetBytes(finalContent));

    private readonly TaskCompletionSource release =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource waiting =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource cancelled =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Waiting => waiting.Task;
    public Task Cancelled => cancelled.Task;

    public void Release() => release.TrySetResult();

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;

    public override long Length =>
        throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default)
    {
        if (initial.Position < initial.Length)
        {
            return await initial.ReadAsync(
                buffer, cancellationToken);
        }

        waiting.TrySetResult();

        try
        {
            await release.Task.WaitAsync(cancellationToken);

            return await final.ReadAsync(
                buffer, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            cancelled.TrySetResult();
            throw;
        }
    }

    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        return ReadAsync(
            buffer.AsMemory(offset, count),
            cancellationToken).AsTask();
    }

    public override int Read(
        byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    public override void Flush() { }

    public override long Seek(
        long offset, SeekOrigin origin) =>
        throw new NotSupportedException();

    public override void SetLength(long value) =>
        throw new NotSupportedException();

    public override void Write(
        byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            release.TrySetCanceled();

            initial.Dispose();
            final.Dispose();
        }

        base.Dispose(disposing);
    }
}

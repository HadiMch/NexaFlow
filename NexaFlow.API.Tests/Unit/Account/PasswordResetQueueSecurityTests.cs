using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetQueueSecurityTests
{
    [Fact]
    public async Task ConcurrentProducers_CannotExceedCapacity()
    {
        const int capacity = 8;

        var queue = new PasswordResetRequestQueue(capacity);

        var submissions = Enumerable.Range(0, 64)
            .Select(index => Task.Run(() =>
                queue.TryEnqueue(
                    new PasswordResetQueueItem(
                        $"synthetic-{index}@example.com",
                        DateTimeOffset.UtcNow))))
            .ToArray();

        var results = await Task.WhenAll(submissions);

        Assert.Equal(
            capacity,
            results.Count(result => result));

        Assert.Equal(
            64 - capacity,
            results.Count(result => !result));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var emails = new HashSet<string>();

        for (var index = 0; index < capacity; index++)
        {
            var item = await queue.DequeueAsync(timeout.Token);

            Assert.True(emails.Add(item.Email));
        }

        Assert.Equal(capacity, emails.Count);
    }

    [Fact]
    public void QueueItem_ToString_DoesNotExposeEmail()
    {
        var item = new PasswordResetQueueItem(
            "private@example.com",
            DateTimeOffset.UtcNow);

        Assert.DoesNotContain(
            item.Email,
            item.ToString());
    }

    [Fact]
    public void QueueItem_PreservesSubmissionTimestamp()
    {
        var now = DateTimeOffset.UtcNow;

        var item = new PasswordResetQueueItem(
            "recovery@example.com", now);

        Assert.Equal(now, item.SubmittedAt);
    }

    [Fact]
    public void QueueItem_TrimsEmail()
    {
        var item = new PasswordResetQueueItem(
            "  recovery@example.com  ",
            DateTimeOffset.UtcNow);

        Assert.Equal("recovery@example.com", item.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("user@example.com\r\n")]
    [InlineData("user\0@example.com")]
    public void InvalidQueueItem_IsRejected(string? email)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new PasswordResetQueueItem(
                email!,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ExcessivelyLongEmail_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new PasswordResetQueueItem(
                new string('a', 255),
                DateTimeOffset.UtcNow));
    }
}

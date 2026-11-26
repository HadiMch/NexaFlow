using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetSubmissionSecurityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid-email")]
    [InlineData("user@")]
    [InlineData("@example.com")]
    [InlineData("user@example.com\r\n")]
    [InlineData("user\0@example.com")]
    [InlineData("user\t@example.com")]
    public void InvalidEmail_IsRejectedWithoutConsumingCapacity(
        string? email)
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        Assert.False(service.TrySubmit(email));

        Assert.True(service.TrySubmit("valid@example.com"));
    }

    [Fact]
    public void OversizedEmail_IsRejected()
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        var email = new string('a', 255) + "@example.com";

        Assert.False(service.TrySubmit(email));

        Assert.True(service.TrySubmit("valid@example.com"));
    }

    [Fact]
    public async Task ArbitraryValidAddresses_AreAcceptedUniformly()
    {
        var queue = new PasswordResetRequestQueue(2);
        var service = CreateService(queue);

        var first = $"{Guid.NewGuid():N}@example.com";
        var second = $"{Guid.NewGuid():N}@example.com";

        Assert.True(service.TrySubmit(first));
        Assert.True(service.TrySubmit(second));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        Assert.Equal(
            first,
            (await queue.DequeueAsync(timeout.Token)).Email);

        Assert.Equal(
            second,
            (await queue.DequeueAsync(timeout.Token)).Email);
    }

    [Fact]
    public async Task ConcurrentSubmissions_RespectQueueCapacity()
    {
        const int capacity = 8;

        var queue = new PasswordResetRequestQueue(capacity);
        var service = CreateService(queue);

        var tasks = Enumerable.Range(0, 64)
            .Select(index => Task.Run(() =>
                service.TrySubmit(
                    $"synthetic-{index}@example.com")))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(
            capacity,
            results.Count(result => result));

        Assert.Equal(
            64 - capacity,
            results.Count(result => !result));
    }

    private static PasswordResetSubmissionService CreateService(
        PasswordResetRequestQueue queue)
    {
        return new PasswordResetSubmissionService(
            queue,
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityOptions
                {
                    PasswordResetEnabled = true
                }),
            TimeProvider.System);
    }
}

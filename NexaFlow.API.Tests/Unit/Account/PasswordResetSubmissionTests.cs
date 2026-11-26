using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetSubmissionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidEmail_IsQueued()
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        Assert.True(service.TrySubmit("recovery@example.com"));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("recovery@example.com", item.Email);
        Assert.Equal(Now, item.SubmittedAt);
    }

    [Fact]
    public async Task Email_IsTrimmedBeforeSubmission()
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        Assert.True(service.TrySubmit(
            "  recovery@example.com  "));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("recovery@example.com", item.Email);
    }

    [Fact]
    public async Task EmailCasing_IsPreserved()
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        Assert.True(service.TrySubmit(
            "Recovery@Example.com"));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("Recovery@Example.com", item.Email);
    }

    [Fact]
    public async Task FullQueue_RejectsSubmissionWithoutReplacingItem()
    {
        var queue = new PasswordResetRequestQueue(1);
        var service = CreateService(queue);

        Assert.True(service.TrySubmit("first@example.com"));
        Assert.False(service.TrySubmit("second@example.com"));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        var item = await queue.DequeueAsync(timeout.Token);

        Assert.Equal("first@example.com", item.Email);

        Assert.True(service.TrySubmit("third@example.com"));
    }

    [Fact]
    public void DisabledRecovery_RejectsSubmission()
    {
        var queue = new PasswordResetRequestQueue(1);

        var disabled = CreateService(queue, enabled: false);
        var enabled = CreateService(queue);

        Assert.False(disabled.TrySubmit("recovery@example.com"));

        Assert.True(enabled.TrySubmit("another@example.com"));
    }

    [Fact]
    public void Recovery_IsDisabledByDefault()
    {
        Assert.False(
            new AccountSecurityOptions().PasswordResetEnabled);
    }

    private static PasswordResetSubmissionService CreateService(
        PasswordResetRequestQueue queue,
        bool enabled = true)
    {
        return new PasswordResetSubmissionService(
            queue,
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityOptions
                {
                    PasswordResetEnabled = enabled
                }),
            new FixedClock());
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

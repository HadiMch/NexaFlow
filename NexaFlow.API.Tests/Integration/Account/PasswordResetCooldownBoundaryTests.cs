using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetCooldownBoundaryTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false, 30, false)]
    [InlineData(false, 119, false)]
    [InlineData(false, 120, true)]
    [InlineData(false, 121, true)]
    [InlineData(true, 30, false)]
    [InlineData(true, 119, false)]
    [InlineData(true, 120, true)]
    [InlineData(true, 121, true)]
    public async Task TerminalRequest_EnforcesCooldown(
        bool consumed,
        int ageSeconds,
        bool expected)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-boundary");

        var previous = CreateRequest(
            user,
            Now.UtcDateTime.AddSeconds(-ageSeconds));

        if (consumed)
        {
            previous.ConsumedAt =
                previous.CreatedAt.AddSeconds(1);
        }
        else
        {
            previous.CancelledAt =
                previous.CreatedAt.AddSeconds(1);
        }

        var stamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db, new FixedClock());

        var replacement = CreateRequest(user, Now.UtcDateTime);

        Assert.Equal(
            expected,
            await store.TryCreateAsync(
                replacement,
                TimeSpan.FromMinutes(2)));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == previous.Id);

        Assert.Equal(previous.ConsumedAt, stored.ConsumedAt);
        Assert.Equal(previous.CancelledAt, stored.CancelledAt);
        Assert.Equal(stamp, stored.ConcurrencyStamp);

        Assert.Equal(
            expected,
            await fixture.Db.PendingPasswordResets
                .AnyAsync(item => item.Id == replacement.Id));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

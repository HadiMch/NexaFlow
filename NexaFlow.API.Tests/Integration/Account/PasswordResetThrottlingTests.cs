using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetThrottlingTests
{
    private static readonly TimeSpan Cooldown =
        TimeSpan.FromMinutes(2);

    private static readonly DateTimeOffset Now =
        new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FirstRequest_IsAccepted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-throttle-first");

        var store = new PendingPasswordResetStore(
            fixture.Db, new FixedClock());

        Assert.True(await store.TryCreateAsync(
            CreateRequest(user, Now.UtcDateTime),
            Cooldown));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(14)]
    public async Task ExistingValidRequest_IsPreserved(int ageMinutes)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-preserve");

        var previous = CreateRequest(
            user,
            Now.UtcDateTime.AddMinutes(-ageMinutes));

        var stamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db, new FixedClock());

        Assert.False(await store.TryCreateAsync(
            CreateRequest(user, Now.UtcDateTime),
            Cooldown));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(previous.Id, stored.Id);
        Assert.Equal(stamp, stored.ConcurrencyStamp);
        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
        Assert.Equal(previous.TokenHash, stored.TokenHash);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(60)]
    public async Task ExpiredRequest_CanBeReplaced(int ageMinutes)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-expired-throttle");

        var previous = CreateRequest(
            user,
            Now.UtcDateTime.AddMinutes(-ageMinutes));

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var replacement = CreateRequest(user, Now.UtcDateTime);

        var store = new PendingPasswordResetStore(
            fixture.Db, new FixedClock());

        Assert.True(await store.TryCreateAsync(
            replacement, Cooldown));

        var requests = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        Assert.NotNull(
            Assert.Single(requests,
                item => item.Id == previous.Id).CancelledAt);

        var active = Assert.Single(requests, item =>
            item.CancelledAt == null &&
            item.ConsumedAt == null);

        Assert.Equal(replacement.Id, active.Id);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

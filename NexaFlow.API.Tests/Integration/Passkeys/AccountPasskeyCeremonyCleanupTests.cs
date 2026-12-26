using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyCeremonyCleanupTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static AccountPasskeyCeremony CreateCeremony(
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        bool consumed = false)
    {
        return new AccountPasskeyCeremony
        {
            Id = Guid.NewGuid(),
            Purpose = AccountPasskeyCeremonyPurpose.Authentication,
            OptionsJson = "{}",
            ChallengeHash = "test-hash",
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
            ConsumedAt = consumed ? createdAt : null
        };
    }

    [Fact]
    public async Task Cleanup_DeletesExpiredAndRetainsActiveCeremonies()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var now = new DateTimeOffset(2000, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var expired = CreateCeremony(
            now.AddMinutes(-10),
            now.AddMinutes(-5));

        var consumed = CreateCeremony(
            now.AddMinutes(-10),
            now.AddMinutes(-4),
            consumed: true);

        var active = CreateCeremony(
            now,
            now.AddMinutes(5));

        fixture.Db.Set<AccountPasskeyCeremony>().AddRange(
            expired,
            consumed,
            active);

        await fixture.Db.SaveChangesAsync();

        var deleted =
            await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
                fixture.Db,
                new FixedTimeProvider(now),
                CancellationToken.None);

        Assert.Equal(2, deleted);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.Set<AccountPasskeyCeremony>()
            .AnyAsync(x => x.Id == expired.Id));

        Assert.False(await fixture.Db.Set<AccountPasskeyCeremony>()
            .AnyAsync(x => x.Id == consumed.Id));

        Assert.True(await fixture.Db.Set<AccountPasskeyCeremony>()
            .AnyAsync(x => x.Id == active.Id));
    }

    [Fact]
    public async Task Cleanup_DeletesNoMoreThanOneHundredRecordsPerBatch()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var now = new DateTimeOffset(2000, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var expired = Enumerable.Range(0, 105)
            .Select(_ => CreateCeremony(
                now.AddMinutes(-10),
                now.AddMinutes(-5)))
            .ToArray();

        fixture.Db.Set<AccountPasskeyCeremony>().AddRange(expired);
        await fixture.Db.SaveChangesAsync();

        var firstBatch =
            await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
                fixture.Db,
                new FixedTimeProvider(now),
                CancellationToken.None);

        Assert.Equal(100, firstBatch);

        fixture.Db.ChangeTracker.Clear();

        var secondBatch =
            await AccountPasskeyCeremonyCleanup.DeleteExpiredBatchAsync(
                fixture.Db,
                new FixedTimeProvider(now),
                CancellationToken.None);

        Assert.Equal(5, secondBatch);

        fixture.Db.ChangeTracker.Clear();

        var expiredIds = expired.Select(x => x.Id).ToArray();

        Assert.Equal(
            0,
            await fixture.Db.Set<AccountPasskeyCeremony>()
                .CountAsync(x => expiredIds.Contains(x.Id)));
    }
}

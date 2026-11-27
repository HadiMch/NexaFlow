using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeIssuanceReplacementTests
{
    [Fact]
    public async Task StaleRequest_CannotDisplaceCurrentVerification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-stale-replacement");

        var obsolete = CreateRequest(user);
        var originalStamp = user.SecurityStamp!;

        Assert.True((await fixture.Users
            .UpdateSecurityStampAsync(user)).Succeeded);

        var current = CreateRequest(user);
        var currentStamp = user.SecurityStamp!;

        Assert.NotEqual(originalStamp, currentStamp);

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        Assert.True(await store.ReplaceForAccountAsync(
            current, currentStamp));

        Assert.False(await store.ReplaceForAccountAsync(
            obsolete, originalStamp));

        var stored = Assert.Single(
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(current.Id, stored.Id);
        Assert.Equal(current.TokenHash, stored.TokenHash);
        Assert.Equal(current.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task ExpiredReplacement_PreservesCurrentVerification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-expired-replacement");

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        var current = CreateRequest(user);

        Assert.True(await store.ReplaceForAccountAsync(
            current, user.SecurityStamp!));

        var expired = CreateRequest(user);

        expired.CreatedAt = DateTime.UtcNow.AddHours(-2);
        expired.ExpiresAt = DateTime.UtcNow.AddHours(-1);

        Assert.False(await store.ReplaceForAccountAsync(
            expired, user.SecurityStamp!));

        var stored = Assert.Single(
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(current.Id, stored.Id);
        Assert.Equal(current.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
    }
}

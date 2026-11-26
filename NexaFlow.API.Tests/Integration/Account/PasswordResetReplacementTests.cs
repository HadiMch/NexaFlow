using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetReplacementTests
{
    [Fact]
    public async Task FirstRequest_IsPersisted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-first-request");
        var request = CreateRequest(user);

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await store.ReplaceAsync(request));

        Assert.True(await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item => item.Id == request.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Replacement_CancelsPreviousRequest(bool expired)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-replacement");

        var previous = CreateRequest(
            user,
            expired
                ? DateTime.UtcNow.AddHours(-1)
                : DateTime.UtcNow);

        var originalStamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var replacement = CreateRequest(user);

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await store.ReplaceAsync(replacement));

        fixture.Db.ChangeTracker.Clear();

        var original = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == previous.Id);

        var current = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == replacement.Id);

        Assert.NotNull(original.CancelledAt);
        Assert.Null(original.ConsumedAt);

        Assert.NotEqual(
            originalStamp,
            original.ConcurrencyStamp);

        Assert.Null(current.CancelledAt);
        Assert.Null(current.ConsumedAt);
    }

    [Fact]
    public async Task Replacement_DoesNotModifyAnotherUsersRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = await fixture.CreateUserAsync("reset-owner");
        var second = await fixture.CreateUserAsync("reset-other");

        var otherRequest = CreateRequest(second);
        var originalStamp = otherRequest.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(otherRequest);
        await fixture.Db.SaveChangesAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await store.ReplaceAsync(CreateRequest(first)));

        fixture.Db.ChangeTracker.Clear();

        var other = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == otherRequest.Id);

        Assert.Null(other.CancelledAt);
        Assert.Null(other.ConsumedAt);

        Assert.Equal(
            originalStamp,
            other.ConcurrencyStamp);
    }

    [Fact]
    public async Task ExpiredReplacement_DoesNotCancelExistingRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-expired-new");

        var previous = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var expired = CreateRequest(
            user,
            DateTime.UtcNow.AddHours(-1));

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await store.ReplaceAsync(expired));

        var current = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(previous.Id, current.Id);
        Assert.Null(current.CancelledAt);
    }
}

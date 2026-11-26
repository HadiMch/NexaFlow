using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetPersistenceTests
{
    [Fact]
    public async Task ValidRequest_CanBePersisted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-persistence");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(user.Email, stored.OriginalEmail);
        Assert.Equal(request.TokenHash, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.True(stored.ExpiresAt > stored.CreatedAt);
        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
        Assert.NotEqual(Guid.Empty, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ConsumedRequest_AllowsNewRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-consumed");
        var request = CreateRequest(user);

        request.ConsumedAt = request.CreatedAt.AddSeconds(1);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingPasswordResets.Add(CreateRequest(user));
        await fixture.Db.SaveChangesAsync();

        Assert.Equal(
            2,
            await fixture.Db.PendingPasswordResets
                .CountAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task CancelledRequest_AllowsNewRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancelled");
        var request = CreateRequest(user);

        request.CancelledAt = request.CreatedAt.AddSeconds(1);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingPasswordResets.Add(CreateRequest(user));
        await fixture.Db.SaveChangesAsync();

        Assert.Equal(
            2,
            await fixture.Db.PendingPasswordResets
                .CountAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task DifferentUsers_CanHaveIndependentActiveRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = await fixture.CreateUserAsync("reset-first");
        var second = await fixture.CreateUserAsync("reset-second");

        fixture.Db.PendingPasswordResets.AddRange(
            CreateRequest(first),
            CreateRequest(second));

        await fixture.Db.SaveChangesAsync();

        Assert.True(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == first.Id));

        Assert.True(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == second.Id));
    }
}

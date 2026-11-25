using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PendingEmailChangeCancellationTests
{
    [Fact]
    public async Task Cancellation_WithIncorrectOwner_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner =
            await fixture.CreateUserAsync("cancel-owner");

        var otherUser =
            await fixture.CreateUserAsync("cancel-other");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                owner,
                CreateRequest())).Succeeded);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == owner.Id);

        var store = CreateStore(fixture);

        var cancelled = await store.CancelAsync(
            pending.Id,
            otherUser.Id);

        Assert.False(cancelled);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == pending.Id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.Equal(
            pending.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task Cancellation_UpdatesConcurrencyStamp()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("cancel-stamp");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest())).Succeeded);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        var store = CreateStore(fixture);

        Assert.True(
            await store.CancelAsync(pending.Id, user.Id));

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == pending.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.NotEqual(
            pending.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task RepeatedCancellation_DoesNotModifyRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("cancel-repeat");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest())).Succeeded);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        var store = CreateStore(fixture);

        Assert.True(
            await store.CancelAsync(pending.Id, user.Id));

        var firstCancellation =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item => item.Id == pending.Id);

        Assert.False(
            await store.CancelAsync(pending.Id, user.Id));

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == pending.Id);

        Assert.Equal(
            firstCancellation.CancelledAt,
            stored.CancelledAt);

        Assert.Equal(
            firstCancellation.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ConsumedRequest_CannotBeCancelled()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("cancel-consumed");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest())).Succeeded);

        var pending = await fixture.Db.PendingEmailChanges
            .SingleAsync(item => item.UserId == user.Id);

        pending.ConsumedAt = DateTime.UtcNow;
        pending.ConcurrencyStamp = Guid.NewGuid();

        await fixture.Db.SaveChangesAsync();

        var originalStamp = pending.ConcurrencyStamp;

        var store = CreateStore(fixture);

        Assert.False(
            await store.CancelAsync(pending.Id, user.Id));

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == pending.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            originalStamp,
            stored.ConcurrencyStamp);
    }

    private static PendingEmailChangeStore CreateStore(
        AuthenticationTestFixture fixture)
    {
        return new PendingEmailChangeStore(
            fixture.Db,
            TimeProvider.System);
    }

    private static RequestEmailChangeDto CreateRequest()
    {
        return new RequestEmailChangeDto
        {
            NewEmail =
                $"replacement-{Guid.NewGuid():N}@example.com",

            CurrentPassword =
                AuthenticationTestFixture.Password
        };
    }
}
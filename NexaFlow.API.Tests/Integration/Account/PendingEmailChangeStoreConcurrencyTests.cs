using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PendingEmailChangeStoreConcurrencyTests
{
    [Fact]
    public async Task DelayedCancellation_CannotCancelReplacement()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("cancel-delayed");

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest())).Succeeded);

        var previous = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.True(
            (await fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest())).Succeeded);

        var replacement = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.CancelledAt == null &&
                item.ConsumedAt == null);

        var store = new PendingEmailChangeStore(
            fixture.Db,
            TimeProvider.System);

        var cancelled = await store.CancelAsync(
            previous.Id,
            user.Id);

        Assert.False(cancelled);

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == replacement.Id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.Equal(
            replacement.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(
            replacement.TokenHash,
            stored.TokenHash);
    }

    [Fact]
    public async Task CompetingRequests_LeaveExactlyOneActiveRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("store-concurrent");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                fixture.Db.Database.GetConnectionString()!)
            .Options;

        await using var firstContext =
            new AppDbContext(options);

        await using var secondContext =
            new AppDbContext(options);

        var firstStore = new PendingEmailChangeStore(
            firstContext,
            TimeProvider.System);

        var secondStore = new PendingEmailChangeStore(
            secondContext,
            TimeProvider.System);

        var firstRequest = CreatePending(user);
        var secondRequest = CreatePending(user);

        var results = await Task.WhenAll(
            firstStore.ReplaceAsync(firstRequest),
            secondStore.ReplaceAsync(secondRequest));

        Assert.Contains(true, results);

        var requests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        var active = Assert.Single(
            requests,
            item =>
                item.CancelledAt == null &&
                item.ConsumedAt == null);

        Assert.Contains(
            active.Id,
            new[] { firstRequest.Id, secondRequest.Id });

        Assert.Equal(
            results.Count(result => result),
            requests.Count);

        Assert.All(
            requests.Where(item => item.Id != active.Id),
            item => Assert.NotNull(item.CancelledAt));
    }

    private static PendingEmailChange CreatePending(
        ApplicationUser user)
    {
        var email =
            $"replacement-{Guid.NewGuid():N}@example.com";

        var now = DateTime.UtcNow;

        return new PendingEmailChange
        {
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = email,
            NormalizedNewEmail = email.ToUpperInvariant(),
            TokenHash = new string('A', 64),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30),
            ConcurrencyStamp = Guid.NewGuid()
        };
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
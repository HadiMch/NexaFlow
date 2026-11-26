using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetCancellationTests
{
    [Fact]
    public async Task ActiveRequest_CanBeCancelled()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancel");
        var request = CreateRequest(user);
        var stamp = request.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await service.CancelAsync(
            request.Id,
            user.Id));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
        Assert.NotEqual(stamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task RepeatedCancellation_DoesNotModifyRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-repeat-cancel");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await service.CancelAsync(request.Id, user.Id));

        var first = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.False(await service.CancelAsync(request.Id, user.Id));

        var second = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(first.CancelledAt, second.CancelledAt);
        Assert.Equal(first.ConcurrencyStamp, second.ConcurrencyStamp);
    }

    [Fact]
    public async Task ExpiredRequest_CanBeCancelled()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-expired-cancel");

        var request = CreateRequest(
            user,
            DateTime.UtcNow.AddHours(-1));

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await service.CancelAsync(request.Id, user.Id));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.CancelledAt);
    }

    [Fact]
    public async Task Cancellation_AllowsNewActiveRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancel-new");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await service.CancelAsync(request.Id, user.Id));

        fixture.Db.ChangeTracker.Clear();

        var replacement = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(replacement);
        await fixture.Db.SaveChangesAsync();

        Assert.Equal(
            1,
            await fixture.Db.PendingPasswordResets.CountAsync(item =>
                item.UserId == user.Id &&
                item.ConsumedAt == null &&
                item.CancelledAt == null));
    }
}

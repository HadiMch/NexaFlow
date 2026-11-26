using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetCancellationSecurityTests
{
    [Fact]
    public async Task AnotherAccount_CannotCancelRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("reset-cancel-owner");
        var other = await fixture.CreateUserAsync("reset-cancel-other");

        var request = CreateRequest(owner);
        var stamp = request.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await service.CancelAsync(
            request.Id,
            other.Id));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.CancelledAt);
        Assert.Equal(stamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ConsumedRequest_CannotBeCancelled()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancel-consumed");
        var request = CreateRequest(user);

        request.ConsumedAt = request.CreatedAt.AddSeconds(1);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await service.CancelAsync(request.Id, user.Id));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(request.ConsumedAt, stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
        Assert.Equal(request.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task UnknownRequest_ReturnsFalse()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancel-unknown");

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await service.CancelAsync(
            Guid.NewGuid(),
            user.Id));
    }

    [Fact]
    public async Task EmptyRequestIdentifier_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CancelAsync(Guid.Empty, "synthetic-account"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task InvalidAccountIdentifier_IsRejected(string? userId)
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CancelAsync(Guid.NewGuid(), userId!));
    }

    [Fact]
    public async Task CancelledOperation_DoesNotModifyRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancel-operation");
        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var service = new PasswordResetCancellationService(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.CancelAsync(
                request.Id,
                user.Id,
                cancellation.Token));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.CancelledAt);
        Assert.Equal(request.ConcurrencyStamp, stored.ConcurrencyStamp);
    }
}

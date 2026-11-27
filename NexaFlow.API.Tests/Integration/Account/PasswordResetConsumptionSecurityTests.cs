using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConsumptionSecurityTests
{
    [Theory]
    [InlineData("wrong-id")]
    [InlineData("wrong-owner")]
    [InlineData("wrong-stamp")]
    [InlineData("wrong-email")]
    [InlineData("wrong-hash")]
    [InlineData("empty-id")]
    [InlineData("empty-stamp")]
    public async Task ModifiedRequest_IsRejected(string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-modified");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var originalId = request.Id;
        var originalStamp = request.ConcurrencyStamp;

        fixture.Db.ChangeTracker.Clear();

        switch (scenario)
        {
            case "wrong-id":
                request.Id = Guid.NewGuid();
                break;

            case "wrong-owner":
                request.UserId = Guid.NewGuid().ToString();
                break;

            case "wrong-stamp":
                request.ConcurrencyStamp = Guid.NewGuid();
                break;

            case "wrong-email":
                request.OriginalEmail = "different@example.com";
                break;

            case "wrong-hash":
                request.TokenHash = new string('0', 64);
                break;

            case "empty-id":
                request.Id = Guid.Empty;
                break;

            case "empty-stamp":
                request.ConcurrencyStamp = Guid.Empty;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await consumer.ConsumeAsync(request));

        await transaction.CommitAsync();

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == originalId);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
        Assert.Equal(originalStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ConsumptionWithoutTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-no-transaction");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => consumer.ConsumeAsync(request));
    }

    [Fact]
    public async Task CancelledOperation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-cancellation");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => consumer.ConsumeAsync(
                request,
                cancellation.Token));
    }
}

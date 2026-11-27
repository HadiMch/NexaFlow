using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConsumptionTests
{
    [Fact]
    public async Task ValidRequest_IsConsumedAndStampRotated()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-success");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var originalStamp = request.ConcurrencyStamp;

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await consumer.ConsumeAsync(request));

        await transaction.CommitAsync();

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.NotEqual(
            originalStamp,
            stored.ConcurrencyStamp);

        Assert.True(stored.ConsumedAt >= stored.CreatedAt);
        Assert.True(stored.ConsumedAt < stored.ExpiresAt);

        Assert.Equal(request.TokenHash, stored.TokenHash);
        Assert.Equal(request.UserId, stored.UserId);
        Assert.Equal(request.OriginalEmail, stored.OriginalEmail);
    }

    [Fact]
    public async Task RolledBackConsumption_PreservesOriginalRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-rollback");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var originalStamp = request.ConcurrencyStamp;

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var consumer = new PasswordResetRequestConsumer(
                fixture.Db,
                TimeProvider.System);

            Assert.True(await consumer.ConsumeAsync(request));

            await transaction.RollbackAsync();
        }

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            originalStamp,
            stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task RepeatedConsumption_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-repeated");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await consumer.ConsumeAsync(request));

        Assert.False(await consumer.ConsumeAsync(request));

        await transaction.CommitAsync();
    }
}

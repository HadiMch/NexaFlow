using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConsumptionLifecycleTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    public async Task InvalidPersistedState_IsRejected(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-lifecycle");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        switch (scenario)
        {
            case "expired":
                request.CreatedAt = DateTime.UtcNow.AddHours(-1);
                request.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
                break;

            case "future":
                request.CreatedAt = DateTime.UtcNow.AddMinutes(5);
                request.ExpiresAt = DateTime.UtcNow.AddMinutes(20);
                break;

            case "consumed":
                request.ConsumedAt = request.CreatedAt.AddSeconds(1);
                break;

            case "cancelled":
                request.CancelledAt = request.CreatedAt.AddSeconds(1);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        var original = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var consumer = new PasswordResetRequestConsumer(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await consumer.ConsumeAsync(request));

        await transaction.CommitAsync();

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(original.ConsumedAt, stored.ConsumedAt);
        Assert.Equal(original.CancelledAt, stored.CancelledAt);
        Assert.Equal(
            original.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }
}

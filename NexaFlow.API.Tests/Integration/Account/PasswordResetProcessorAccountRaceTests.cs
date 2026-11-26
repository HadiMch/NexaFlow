using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorAccountRaceTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("email")]
    [InlineData("stamp")]
    public async Task ConcurrentAccountChange_PreventsDelivery(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-account-race");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(1);

        var processing = ProcessAsync(
            fixture,
            user.Email!,
            cancellationToken: timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(processing.IsCompleted);

            var changed = await db.Users.FindAsync(
                new object?[] { user.Id },
                timeout.Token);

            Assert.NotNull(changed);

            switch (scenario)
            {
                case "inactive":
                    changed.IsActive = false;
                    break;

                case "unconfirmed":
                    changed.EmailConfirmed = false;
                    break;

                case "email":
                    changed.Email = $"{Guid.NewGuid():N}@example.com";
                    break;

                case "stamp":
                    changed.SecurityStamp = Guid.NewGuid().ToString();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(scenario));
            }

            await db.SaveChangesAsync(timeout.Token);
        }
        finally
        {
            interceptor.Disarm();

            await processing;
        }

        var result = await processing;

        Assert.True(
            result == PasswordResetProcessingResult.AccountChanged ||
            result == PasswordResetProcessingResult.Throttled);

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.ConsumedAt == null &&
                item.CancelledAt == null));
    }
}

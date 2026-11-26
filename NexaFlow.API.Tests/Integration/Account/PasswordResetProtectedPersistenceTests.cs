using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProtectedPersistenceTests
{
    [Fact]
    public async Task CurrentAccount_CanCreateRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-protected-current");

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await store.TryCreateForAccountAsync(
            CreateRequest(user),
            user.SecurityStamp!,
            TimeSpan.FromMinutes(2)));
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("email")]
    [InlineData("stamp")]
    public async Task StaleAccountState_PreventsPersistence(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-protected-stale");

        var previous = CreateRequest(
            user,
            DateTime.UtcNow.AddHours(-1));

        var originalStamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var expectedStamp = user.SecurityStamp!;
        var replacement = CreateRequest(user);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var changed = await db.Users.FindAsync(user.Id);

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
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await db.SaveChangesAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.False(await store.TryCreateForAccountAsync(
            replacement,
            expectedStamp,
            TimeSpan.FromMinutes(2)));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(previous.Id, stored.Id);
        Assert.Equal(originalStamp, stored.ConcurrencyStamp);
        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);
    }
}

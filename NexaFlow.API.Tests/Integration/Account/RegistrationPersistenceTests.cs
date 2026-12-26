using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account
    .RegistrationPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class RegistrationPersistenceTests
{
    [Fact]
    public async Task ValidRequest_CanBePersisted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-persistence");
        var request = CreateRequest(user);

        fixture.Db.PendingAccountRegistrations.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingAccountRegistrations
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(user.Email, stored.Email);
        Assert.Equal(user.NormalizedEmail, stored.NormalizedEmail);
        Assert.Equal(user.SecurityStamp, stored.SecurityStamp);
        Assert.Equal(request.WorkspaceName, stored.WorkspaceName);
        Assert.Equal(request.TokenHash, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.Equal(request.CreatedAt, stored.CreatedAt);
        Assert.Equal(request.ExpiresAt, stored.ExpiresAt);
        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
        Assert.NotEqual(Guid.Empty, stored.ConcurrencyStamp);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TerminalRequest_AllowsReplacement(bool consumed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("registration-terminal");
        var request = CreateRequest(user);

        if (consumed)
        {
            request.ConsumedAt = request.CreatedAt.AddSeconds(1);
        }
        else
        {
            request.CancelledAt = request.CreatedAt.AddSeconds(1);
        }

        fixture.Db.PendingAccountRegistrations.Add(request);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingAccountRegistrations.Add(CreateRequest(user));
        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.PendingAccountRegistrations
            .CountAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task DifferentUsers_HaveIndependentRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = await fixture.CreateUserAsync("registration-first");
        var second = await fixture.CreateUserAsync("registration-second");

        fixture.Db.PendingAccountRegistrations.AddRange(
            CreateRequest(first),
            CreateRequest(second));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.PendingAccountRegistrations
            .CountAsync(item =>
                item.UserId == first.Id ||
                item.UserId == second.Id));
    }
}

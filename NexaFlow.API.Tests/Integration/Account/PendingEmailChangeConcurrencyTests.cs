using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PendingEmailChangeConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StaleRequestModification_IsRejected(
        bool consumeFirst)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-concurrency");

        var email =
            $"replacement-{Guid.NewGuid():N}@example.com";

        var request = new PendingEmailChange
        {
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = email,
            NormalizedNewEmail = email.ToUpperInvariant(),
            TokenHash = new string('A', 64),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        fixture.Db.PendingEmailChanges.Add(request);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                fixture.Db.Database.GetConnectionString()!)
            .Options;

        await using var firstContext =
            new AppDbContext(options);

        await using var secondContext =
            new AppDbContext(options);

        var firstCopy = await firstContext.PendingEmailChanges
            .SingleAsync(item => item.Id == request.Id);

        var secondCopy = await secondContext.PendingEmailChanges
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(
            firstCopy.ConcurrencyStamp,
            secondCopy.ConcurrencyStamp);

        if (consumeFirst)
        {
            firstCopy.ConsumedAt = DateTime.UtcNow;
        }
        else
        {
            firstCopy.CancelledAt = DateTime.UtcNow;
        }

        firstCopy.ConcurrencyStamp = Guid.NewGuid();

        await firstContext.SaveChangesAsync();

        if (consumeFirst)
        {
            secondCopy.CancelledAt = DateTime.UtcNow;
        }
        else
        {
            secondCopy.ConsumedAt = DateTime.UtcNow;
        }

        secondCopy.ConcurrencyStamp = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(
            firstCopy.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        if (consumeFirst)
        {
            Assert.NotNull(stored.ConsumedAt);
            Assert.Null(stored.CancelledAt);
        }
        else
        {
            Assert.Null(stored.ConsumedAt);
            Assert.NotNull(stored.CancelledAt);
        }
    }
}
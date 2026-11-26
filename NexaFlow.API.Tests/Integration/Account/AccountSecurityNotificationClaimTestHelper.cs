using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountSecurityNotificationClaimTestHelper : IAsyncDisposable
{
    private readonly string userId = $"claim-test-{Guid.NewGuid():N}";
    public AuthenticationTestFixture Fixture { get; } = new();
    public static readonly DateTime Now = new(2001, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    public AccountSecurityNotificationOptions Settings { get; } = new();

    public AccountSecurityNotificationClaimService CreateService(
        NexaFlow.API.Data.AppDbContext? db = null) =>
        new(db ?? Fixture.Db, new FixedClock(new DateTimeOffset(Now)), Microsoft.Extensions.Options.Options.Create(Settings));

    public async Task EnsureQueueIsolatedAsync()
    {
        Assert.False(await Fixture.Db.AccountSecurityNotifications.AnyAsync(n =>
            n.UserId != userId && n.Status == AccountSecurityNotificationStatus.Pending &&
            n.NextAttemptAt <= Now));
    }

    public async Task<AccountSecurityNotification> SeedAsync(
        AccountSecurityNotificationStatus status = AccountSecurityNotificationStatus.Pending,
        int attempts = 0, int dueOffset = 0, bool expired = false,
        int createdOffset = -3600, Guid? id = null)
    {
        var item = new AccountSecurityNotification
        {
            Id = id ?? Guid.NewGuid(),
            UserId = userId,
            EventId = Guid.NewGuid(),
            Type = AccountSecurityNotificationType.EmailChanged,
            RecipientEmail = $"claim-{Guid.NewGuid():N}@example.com",
            CreatedAt = Now.AddSeconds(createdOffset),
            NextAttemptAt = Now.AddSeconds(dueOffset),
            Status = status,
            AttemptCount = attempts
        };
        if (attempts > 0) item.LastAttemptAt = Now.AddMinutes(-5);
        if (status == AccountSecurityNotificationStatus.Processing)
        {
            item.LeaseId = Guid.NewGuid();
            item.LeaseExpiresAt = Now.AddSeconds(expired ? -1 : 60);
        }
        if (status == AccountSecurityNotificationStatus.Delivered) item.DeliveredAt = Now;
        if (status == AccountSecurityNotificationStatus.Failed) item.FailedAt = Now;
        Fixture.Db.AccountSecurityNotifications.Add(item);
        await Fixture.Db.SaveChangesAsync();
        Fixture.Db.ChangeTracker.Clear();
        return item;
    }

    public Task<AccountSecurityNotification> ReloadAsync(Guid id) =>
        Fixture.Db.AccountSecurityNotifications.AsNoTracking().SingleAsync(n => n.Id == id);

    public async ValueTask DisposeAsync()
    {
        try
        {
            Fixture.Db.ChangeTracker.Clear();
            await Fixture.Db.AccountSecurityNotifications.Where(n => n.UserId == userId).ExecuteDeleteAsync();
        }
        finally { await Fixture.DisposeAsync(); }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

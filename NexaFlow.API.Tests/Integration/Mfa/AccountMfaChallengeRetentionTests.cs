using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaChallengeRetentionTests
{
    [Fact]
    public async Task Cleanup_RemovesOnlyOldChallengesForSelectedAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var first = await fixture.CreateUserAsync("mfa-retention-first");
        var second = await fixture.CreateUserAsync("mfa-retention-second");

        var now = DateTime.UtcNow;

        AccountMfaChallenge Create(
            ApplicationUser account,
            DateTime createdAt)
        {
            var token =
                new AccountMfaChallengeTokenService().Generate();

            Assert.True(
                AccountMfaChallengeTokenService.TryHash(
                    token, out var hash));

            return new AccountMfaChallenge
            {
                Id = Guid.NewGuid(),
                UserId = account.Id,
                SecurityStamp = account.SecurityStamp!,
                TokenHash = hash,
                CreatedAt = createdAt,
                ExpiresAt = createdAt.AddMinutes(5)
            };
        }

        var old = Create(first, now.AddDays(-2));
        var recent = Create(first, now.AddHours(-1));
        var active = Create(first, now);
        var unrelated = Create(second, now.AddDays(-2));

        fixture.Db.AccountMfaChallenges.AddRange(
            old, recent, active, unrelated);

        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeRetentionService>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        Assert.Equal(
            1,
            await retention.CleanupAsync(
                first.Id,
                CancellationToken.None));

        await transaction.CommitAsync();

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.AccountMfaChallenges
            .AnyAsync(item => item.Id == old.Id));

        Assert.True(await fixture.Db.AccountMfaChallenges
            .AnyAsync(item => item.Id == recent.Id));

        Assert.True(await fixture.Db.AccountMfaChallenges
            .AnyAsync(item => item.Id == active.Id));

        Assert.True(await fixture.Db.AccountMfaChallenges
            .AnyAsync(item => item.Id == unrelated.Id));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationCleanupTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cleanup_RemovesExpiredAndPreservesActiveOperations(
        bool consumeBeforeExpiration)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var consumer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationConsumer>();

        var cleanup = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationCleanup>();

        var expired = await issuer.IssueAsync(
            "Google",
            ExternalAuthenticationPurpose.SignIn,
            false,
            "/dashboard",
            CancellationToken.None);

        var active = await issuer.IssueAsync(
            "Microsoft",
            ExternalAuthenticationPurpose.SignIn,
            true,
            "/dashboard",
            CancellationToken.None);

        try
        {
            if (consumeBeforeExpiration)
            {
                Assert.NotNull(await consumer.ConsumeAsync(
                    "Google",
                    expired.State,
                    expired.BrowserBinding,
                    CancellationToken.None));
            }

            var createdAt = DateTimeOffset.UtcNow.AddMinutes(-20);
            var expiresAt = createdAt.AddMinutes(5);

            DateTimeOffset? consumedAt = consumeBeforeExpiration
                ? createdAt.AddMinutes(1)
                : null;

            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == expired.OperationId)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.CreatedAt, createdAt)
                    .SetProperty(x => x.ExpiresAt, expiresAt)
                    .SetProperty(x => x.ConsumedAt, consumedAt));

            var removed = await cleanup.DeleteExpiredBatchAsync(
                CancellationToken.None);

            Assert.True(removed >= 1);

            Assert.False(await fixture.Db.ExternalAuthenticationOperations
                .AnyAsync(x => x.Id == expired.OperationId));

            Assert.True(await fixture.Db.ExternalAuthenticationOperations
                .AnyAsync(x => x.Id == active.OperationId));
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x =>
                    x.Id == expired.OperationId ||
                    x.Id == active.OperationId)
                .ExecuteDeleteAsync();
        }
    }
}

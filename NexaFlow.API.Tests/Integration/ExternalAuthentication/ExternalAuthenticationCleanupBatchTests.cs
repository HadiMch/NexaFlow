using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationCleanupBatchTests
{
    [Fact]
    public async Task Cleanup_DeletesOnlyOneBoundedBatch()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var cleanup = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationCleanup>();

        var tokens = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationTokenService>();

        var createdAt = DateTimeOffset.UtcNow.AddDays(-365);

        var operations = Enumerable.Range(0, 105)
            .Select(index =>
            {
                Assert.True(tokens.TryHash(
                    tokens.Generate(), out var stateHash));

                Assert.True(tokens.TryHash(
                    tokens.Generate(), out var browserHash));

                return new ExternalAuthenticationOperation
                {
                    Id = Guid.NewGuid(),
                    Provider = "Google",
                    Purpose = ExternalAuthenticationPurpose.SignIn,
                    StateHash = stateHash,
                    BrowserBindingHash = browserHash,
                    ReturnPath = "/dashboard",
                    CreatedAt = createdAt.AddSeconds(index),
                    ExpiresAt = createdAt.AddSeconds(index).AddMinutes(5)
                };
            })
            .ToArray();

        var identifiers = operations.Select(x => x.Id).ToArray();

        fixture.Db.ExternalAuthenticationOperations.AddRange(operations);

        await fixture.Db.SaveChangesAsync();

        try
        {
            var removed = await cleanup.DeleteExpiredBatchAsync(
                CancellationToken.None);

            Assert.Equal(100, removed);

            var remaining = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .Where(x => identifiers.Contains(x.Id))
                .CountAsync();

            Assert.Equal(5, remaining);
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => identifiers.Contains(x.Id))
                .ExecuteDeleteAsync();
        }
    }
}

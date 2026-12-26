using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationTimeTests
{
    [Theory]
    [InlineData(-10)]
    [InlineData(10)]
    public async Task Consume_RejectsOperationOutsideValidityWindow(
        int offsetMinutes)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var consumer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationConsumer>();

        var issued = await issuer.IssueAsync(
            "Google",
            ExternalAuthenticationPurpose.SignIn,
            true,
            "/dashboard",
            CancellationToken.None);

        try
        {
            var createdAt = DateTimeOffset.UtcNow
                .AddMinutes(offsetMinutes);

            var expiresAt = createdAt.Add(
                ExternalAuthenticationSecurity.ChallengeLifetime);

            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.CreatedAt, createdAt)
                    .SetProperty(x => x.ExpiresAt, expiresAt));

            var result = await consumer.ConsumeAsync(
                "Google",
                issued.State,
                issued.BrowserBinding,
                CancellationToken.None);

            Assert.Null(result);

            var stored = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == issued.OperationId);

            Assert.Null(stored.ConsumedAt);
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteDeleteAsync();
        }
    }
}

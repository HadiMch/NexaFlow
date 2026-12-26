using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationConcurrencyTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Consume_ConcurrentRequests_OnlyOneSucceeds(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var issuanceScope = fixture.CreateIndependentScope();

        var issuer = issuanceScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var issued = await issuer.IssueAsync(
            provider,
            ExternalAuthenticationPurpose.SignIn,
            true,
            "/dashboard",
            CancellationToken.None);

        try
        {
            using var firstScope = fixture.CreateIndependentScope();
            using var secondScope = fixture.CreateIndependentScope();

            var firstConsumer = firstScope.ServiceProvider
                .GetRequiredService<ExternalAuthenticationOperationConsumer>();

            var secondConsumer = secondScope.ServiceProvider
                .GetRequiredService<ExternalAuthenticationOperationConsumer>();

            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

            var results = await Task.WhenAll(
                firstConsumer.ConsumeAsync(
                    provider,
                    issued.State,
                    issued.BrowserBinding,
                    timeout.Token),
                secondConsumer.ConsumeAsync(
                    provider,
                    issued.State,
                    issued.BrowserBinding,
                    timeout.Token));

            Assert.Single(results, result => result is not null);
            Assert.Single(results, result => result is null);

            var operation = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == issued.OperationId);

            Assert.NotNull(operation.ConsumedAt);
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteDeleteAsync();
        }
    }
}

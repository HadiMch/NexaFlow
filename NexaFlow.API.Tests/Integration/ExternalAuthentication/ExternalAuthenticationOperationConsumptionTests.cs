using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationConsumptionTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Consume_RejectsReplay(string provider)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var consumer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationConsumer>();

        var issued = await issuer.IssueAsync(
            provider,
            ExternalAuthenticationPurpose.SignIn,
            true,
            "/dashboard",
            CancellationToken.None);

        try
        {
            var first = await consumer.ConsumeAsync(
                provider,
                issued.State,
                issued.BrowserBinding,
                CancellationToken.None);

            Assert.NotNull(first);
            Assert.Equal(issued.OperationId, first.Id);
            Assert.True(first.RememberMe);
            Assert.NotNull(first.ConsumedAt);

            var replay = await consumer.ConsumeAsync(
                provider,
                issued.State,
                issued.BrowserBinding,
                CancellationToken.None);

            Assert.Null(replay);
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Consume_RejectsWrongBrowserAndProvider(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var consumer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationConsumer>();

        var tokens = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationTokenService>();

        var issued = await issuer.IssueAsync(
            provider,
            ExternalAuthenticationPurpose.SignIn,
            false,
            "/dashboard",
            CancellationToken.None);

        try
        {
            var wrongProvider = provider == "Google"
                ? "Microsoft"
                : "Google";

            Assert.Null(await consumer.ConsumeAsync(
                wrongProvider,
                issued.State,
                issued.BrowserBinding,
                CancellationToken.None));

            Assert.Null(await consumer.ConsumeAsync(
                provider,
                issued.State,
                tokens.Generate(),
                CancellationToken.None));

            Assert.Null(await consumer.ConsumeAsync(
                provider,
                tokens.Generate(),
                issued.BrowserBinding,
                CancellationToken.None));

            var stored = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == issued.OperationId);

            Assert.Null(stored.ConsumedAt);

            Assert.NotNull(await consumer.ConsumeAsync(
                provider,
                issued.State,
                issued.BrowserBinding,
                CancellationToken.None));
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteDeleteAsync();
        }
    }
}

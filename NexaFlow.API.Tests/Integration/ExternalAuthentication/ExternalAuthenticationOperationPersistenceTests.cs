using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationPersistenceTests
{
    [Theory]
    [InlineData("Google", false)]
    [InlineData("Google", true)]
    [InlineData("Microsoft", false)]
    [InlineData("Microsoft", true)]
    public async Task Issue_PersistsSecureOperation(
        string provider,
        bool rememberMe)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var tokens = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationTokenService>();

        var issued = await issuer.IssueAsync(
            provider,
            ExternalAuthenticationPurpose.SignIn,
            rememberMe,
            "/dashboard",
            CancellationToken.None);

        var operation = await fixture.Db.ExternalAuthenticationOperations
            .AsNoTracking()
            .SingleAsync(x => x.Id == issued.OperationId);

        Assert.Equal(provider, operation.Provider);
        Assert.Equal(rememberMe, operation.RememberMe);
        Assert.Equal("/dashboard", operation.ReturnPath);

        Assert.Equal(
            ExternalAuthenticationPurpose.SignIn,
            operation.Purpose);

        Assert.True(tokens.TryHash(issued.State, out var stateHash));

        Assert.True(tokens.TryHash(
            issued.BrowserBinding, out var browserHash));

        Assert.Equal(stateHash, operation.StateHash);
        Assert.Equal(browserHash, operation.BrowserBindingHash);

        Assert.NotEqual(issued.State, operation.StateHash);
        Assert.NotEqual(
            issued.BrowserBinding, operation.BrowserBindingHash);

        Assert.NotEqual(operation.StateHash, operation.BrowserBindingHash);

        Assert.Null(operation.UserId);
        Assert.Null(operation.SessionId);
        Assert.Null(operation.SecurityStamp);
        Assert.Null(operation.ConsumedAt);

        Assert.Equal(
            ExternalAuthenticationSecurity.ChallengeLifetime,
            operation.ExpiresAt - operation.CreatedAt);

        await fixture.Db.ExternalAuthenticationOperations
            .Where(x => x.Id == issued.OperationId)
            .ExecuteDeleteAsync();
    }
}

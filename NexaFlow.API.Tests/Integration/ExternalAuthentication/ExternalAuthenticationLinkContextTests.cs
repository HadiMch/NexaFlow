using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationLinkContextTests
{
    [Fact]
    public async Task Issue_PreservesAccountLinkingContext()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var userId = Guid.NewGuid().ToString();
        var sessionId = Guid.NewGuid();
        var securityStamp = Guid.NewGuid().ToString();

        var issued = await issuer.IssueAsync(
            "Google",
            ExternalAuthenticationPurpose.LinkAccount,
            false,
            "/account",
            CancellationToken.None,
            userId,
            sessionId,
            securityStamp);

        try
        {
            var stored = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == issued.OperationId);

            Assert.Equal(userId, stored.UserId);
            Assert.Equal(sessionId, stored.SessionId);
            Assert.Equal(securityStamp, stored.SecurityStamp);
            Assert.False(stored.RememberMe);

            Assert.Equal(
                ExternalAuthenticationPurpose.LinkAccount,
                stored.Purpose);
        }
        finally
        {
            await fixture.Db.ExternalAuthenticationOperations
                .Where(x => x.Id == issued.OperationId)
                .ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task Issue_RejectsIncompleteLinkingContext(
        bool missingUser,
        bool missingSession,
        bool missingStamp)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            issuer.IssueAsync(
                "Google",
                ExternalAuthenticationPurpose.LinkAccount,
                false,
                "/account",
                CancellationToken.None,
                missingUser ? null : Guid.NewGuid().ToString(),
                missingSession ? null : Guid.NewGuid(),
                missingStamp ? null : Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task Issue_RejectsPersistentLinkingOperation()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var issuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            issuer.IssueAsync(
                "Microsoft",
                ExternalAuthenticationPurpose.LinkAccount,
                true,
                "/account",
                CancellationToken.None,
                Guid.NewGuid().ToString(),
                Guid.NewGuid(),
                Guid.NewGuid().ToString()));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class ExternalAuthenticationMfaChallengeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExternalAuthentication_IssuesChallengeWithRememberMe(
        bool rememberMe)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "external-mfa-" + Guid.NewGuid().ToString("N"));

        var session =
            await AccountMfaTestHelper.CreateSessionAsync(fixture, user);

        await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        using var scope = fixture.CreateIndependentScope();

        var issuance = scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeIssuanceService>();

        var result = await issuance.IssueAfterExternalAuthenticationAsync(
            user.Id,
            rememberMe,
            CancellationToken.None);

        Assert.Equal(AccountMfaOperationStatus.Success, result.Status);
        Assert.NotNull(result.Value);

        var stored = await fixture.Db.AccountMfaChallenges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        Assert.False(string.IsNullOrWhiteSpace(currentUser.SecurityStamp));
        Assert.NotEqual(user.SecurityStamp, currentUser.SecurityStamp);
        Assert.Equal(currentUser.SecurityStamp, stored.SecurityStamp);
        Assert.Equal(rememberMe, stored.RememberMe);
        Assert.Matches("^[0-9A-F]{64}$", stored.TokenHash);
        Assert.NotEqual(result.Value.ChallengeToken, stored.TokenHash);
        Assert.True(stored.ExpiresAt > stored.CreatedAt);
        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(0, stored.FailedAttempts);
        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task ExternalAuthentication_RejectsInactiveAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "external-mfa-inactive-" + Guid.NewGuid().ToString("N"));

        user.IsActive = false;

        var update = await fixture.Users.UpdateAsync(user);
        Assert.True(update.Succeeded);

        using var scope = fixture.CreateIndependentScope();

        var issuance = scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeIssuanceService>();

        var result = await issuance.IssueAfterExternalAuthenticationAsync(
            user.Id,
            false,
            CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidAccount,
            result.Status);

        Assert.Null(result.Value);

        Assert.False(await fixture.Db.AccountMfaChallenges
            .AnyAsync(item => item.UserId == user.Id));
    }
}

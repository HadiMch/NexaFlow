using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationUnlinkingTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task UnlinkAsync_WithPassword_RemovesLoginAndWritesAudit(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-success");
        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AddLoginAsync(fixture, user, provider);

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var result = await service.UnlinkAsync(
            user.Id,
            provider,
            session.Id,
            currentUser.SecurityStamp!,
            CancellationToken.None);

        Assert.Equal(ExternalAuthenticationUnlinkResult.Success, result);

        var remaining = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Empty(remaining);

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginUnlinked)
            .ToListAsync();

        Assert.Single(events);
        Assert.Equal(session.Id, events[0].SessionId);
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task UnlinkAsync_LastAuthenticationMethod_IsRejected(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-last-method");
        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AddLoginAsync(fixture, user, provider);

        var removal = await fixture.Users.RemovePasswordAsync(user);
        Assert.True(removal.Succeeded);

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var result = await service.UnlinkAsync(
            user.Id,
            provider,
            session.Id,
            currentUser.SecurityStamp!,
            CancellationToken.None);

        Assert.Equal(
            ExternalAuthenticationUnlinkResult.LastAuthenticationMethod,
            result);

        var remaining = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Single(remaining);
        Assert.Equal(provider, remaining[0].LoginProvider);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginUnlinked));
    }

    [Theory]
    [InlineData("missing-session")]
    [InlineData("stale-security-stamp")]
    [InlineData("revoked-session")]
    public async Task UnlinkAsync_InvalidSessionContext_IsRejected(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-invalid-session");
        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AddLoginAsync(fixture, user, "Google");

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        var sessionId = scenario == "missing-session"
            ? Guid.NewGuid()
            : session.Id;

        var expectedStamp = scenario == "stale-security-stamp"
            ? Guid.NewGuid().ToString("N")
            : currentUser.SecurityStamp!;

        if (scenario == "revoked-session")
        {
            using var revokeScope = fixture.CreateIndependentScope();

            await revokeScope.ServiceProvider
                .GetRequiredService<AccountSessionRevocationService>()
                .RevokeAsync(
                    user.Id,
                    session.Id,
                    AccountSessionRevocationReasons.UserRequested,
                    CancellationToken.None);
        }

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var result = await service.UnlinkAsync(
            user.Id,
            "Google",
            sessionId,
            expectedStamp,
            CancellationToken.None);

        Assert.Equal(
            ExternalAuthenticationUnlinkResult.AccountUnavailable,
            result);

        var remaining = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Single(remaining);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginUnlinked));
    }

    [Fact]
    public async Task UnlinkAsync_AuditPersistenceFailure_RollsBackLoginRemoval()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-audit-rollback");
        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AddLoginAsync(fixture, user, "Google");

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        fixture.SecurityEventFailure.FailNextWrite();

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ExternalAuthenticationAccountManagementService>();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UnlinkAsync(
                    user.Id,
                    "Google",
                    session.Id,
                    currentUser.SecurityStamp!,
                    CancellationToken.None));
        }

        var remaining = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Single(remaining);
        Assert.Equal("Google", remaining[0].LoginProvider);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginUnlinked));

        fixture.SecurityEventFailure.Reset();
    }

    private static async Task AddLoginAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user,
        string provider)
    {
        var result = await fixture.Users.AddLoginAsync(
            user,
            new UserLoginInfo(
                provider,
                Guid.NewGuid().ToString("N"),
                provider));

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(error => error.Code)));
    }
}
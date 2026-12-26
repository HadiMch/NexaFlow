using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationLinkingTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task LinkAsync_ValidSession_LinksIdentityAndPersistsAuditEvent(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("external-link-success");
        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var principal = CreatePrincipal(
            provider, Guid.NewGuid().ToString("N"));

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationLoginService>();

        var result = await service.LinkAsync(
            user,
            provider,
            principal,
            session.Id,
            user.SecurityStamp!,
            CancellationToken.None);

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(error => error.Code)));

        // Repeating the same link for the same account must be idempotent.
        var repeated = await service.LinkAsync(
            user,
            provider,
            principal,
            session.Id,
            user.SecurityStamp!,
            CancellationToken.None);

        Assert.True(repeated.Succeeded);

        var refreshedUser = await fixture.ReloadUserAsync(user.Id);
        var logins = await fixture.Users.GetLoginsAsync(refreshedUser);

        Assert.Single(logins);
        Assert.Equal(provider, logins[0].LoginProvider);

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginLinked)
            .ToListAsync();

        Assert.Single(events);
        Assert.Equal(session.Id, events[0].SessionId);
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task LinkAsync_IdentityAlreadyOwnedByAnotherAccount_IsRejected(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var firstUser = await fixture.CreateUserAsync(
            "external-link-owner");

        var secondUser = await fixture.CreateUserAsync(
            "external-link-other");

        var firstSession = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, firstUser);

        var secondSession = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, secondUser);

        var principal = CreatePrincipal(
            provider, Guid.NewGuid().ToString("N"));

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationLoginService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationLoginService>();

        var firstResult = await firstService.LinkAsync(
            firstUser,
            provider,
            principal,
            firstSession.Id,
            firstUser.SecurityStamp!,
            CancellationToken.None);

        Assert.True(firstResult.Succeeded);

        var secondResult = await secondService.LinkAsync(
            secondUser,
            provider,
            principal,
            secondSession.Id,
            secondUser.SecurityStamp!,
            CancellationToken.None);

        Assert.False(secondResult.Succeeded);

        Assert.Contains(
            secondResult.Errors,
            error => error.Code == "ExternalLoginAlreadyLinked");

        var firstLogins = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(firstUser.Id));

        var secondLogins = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(secondUser.Id));

        Assert.Single(firstLogins);
        Assert.Empty(secondLogins);
    }

    [Theory]
    [InlineData("missing-session")]
    [InlineData("stale-security-stamp")]
    public async Task LinkAsync_InvalidAuthenticationContext_IsRejected(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "external-link-invalid-context");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var sessionId = scenario == "missing-session"
            ? Guid.NewGuid()
            : session.Id;

        var expectedStamp = scenario == "stale-security-stamp"
            ? Guid.NewGuid().ToString("N")
            : user.SecurityStamp!;

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationLoginService>();

        var result = await service.LinkAsync(
            user,
            "Google",
            CreatePrincipal("Google", Guid.NewGuid().ToString("N")),
            sessionId,
            expectedStamp,
            CancellationToken.None);

        Assert.False(result.Succeeded);

        Assert.Contains(
            result.Errors,
            error => error.Code ==
                "InvalidExternalAuthenticationContext");

        var logins = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Empty(logins);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginLinked));
    }

    private static ClaimsPrincipal CreatePrincipal(
        string provider,
        string subject)
    {
        var issuer = provider switch
        {
            "Google" => "https://accounts.google.com",
            "Microsoft" =>
                "https://login.microsoftonline.com/test-tenant/v2.0",
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };

        return new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim("iss", issuer),
                new Claim("sub", subject)
            ],
            "External"));
    }
}
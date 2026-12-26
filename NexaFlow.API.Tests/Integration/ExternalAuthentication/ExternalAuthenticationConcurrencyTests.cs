using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationConcurrencyTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task LinkAsync_ConcurrentAccountsSameIdentity_OnlyOneAccountWins(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var firstUser = await fixture.CreateUserAsync("link-race-first");
        var secondUser = await fixture.CreateUserAsync("link-race-second");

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

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            firstService.LinkAsync(
                firstUser,
                provider,
                principal,
                firstSession.Id,
                firstUser.SecurityStamp!,
                timeout.Token),

            secondService.LinkAsync(
                secondUser,
                provider,
                principal,
                secondSession.Id,
                secondUser.SecurityStamp!,
                timeout.Token));

        Assert.Single(results, result => result.Succeeded);

        var rejected = Assert.Single(results, result => !result.Succeeded);

        Assert.Contains(
            rejected.Errors,
            error => error.Code == "ExternalLoginAlreadyLinked");

        var firstLogins = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(firstUser.Id));

        var secondLogins = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(secondUser.Id));

        Assert.Equal(1, firstLogins.Count + secondLogins.Count);

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item =>
                (item.UserId == firstUser.Id ||
                 item.UserId == secondUser.Id) &&
                item.Type == AccountSecurityEventType.ExternalLoginLinked)
            .ToListAsync();

        Assert.Single(events);
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task UnlinkAsync_ConcurrentSameProvider_OnlyOneRemovalSucceeds(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-same-race");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AddLoginAsync(fixture, user, provider);

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            firstService.UnlinkAsync(
                user.Id,
                provider,
                session.Id,
                currentUser.SecurityStamp!,
                timeout.Token),

            secondService.UnlinkAsync(
                user.Id,
                provider,
                session.Id,
                currentUser.SecurityStamp!,
                timeout.Token));

        Assert.Single(
            results,
            result => result == ExternalAuthenticationUnlinkResult.Success);

        Assert.Single(
            results,
            result => result == ExternalAuthenticationUnlinkResult.AccountUnavailable);

        var afterUnlink = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(
            currentUser.SecurityStamp,
            afterUnlink.SecurityStamp);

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
    }

    [Fact]
    public async Task UnlinkAsync_ConcurrentDifferentProviders_PreservesLastAuthenticationMethod()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("unlink-last-method-race");

        await AddLoginAsync(fixture, user, "Google");
        await AddLoginAsync(fixture, user, "Microsoft");

        var passwordRemoval = await fixture.Users.RemovePasswordAsync(user);

        Assert.True(
            passwordRemoval.Succeeded,
            string.Join("; ", passwordRemoval.Errors.Select(error => error.Code)));

        var currentUser = await fixture.ReloadUserAsync(user.Id);

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, currentUser);

        using var googleScope = fixture.CreateIndependentScope();
        using var microsoftScope = fixture.CreateIndependentScope();

        var googleService = googleScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var microsoftService = microsoftScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            googleService.UnlinkAsync(
                user.Id,
                "Google",
                session.Id,
                currentUser.SecurityStamp!,
                timeout.Token),

            microsoftService.UnlinkAsync(
                user.Id,
                "Microsoft",
                session.Id,
                currentUser.SecurityStamp!,
                timeout.Token));

        Assert.Single(
            results,
            result => result == ExternalAuthenticationUnlinkResult.Success);

        Assert.Single(
            results,
            result => result == ExternalAuthenticationUnlinkResult.AccountUnavailable);

        var afterUnlink = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(
            currentUser.SecurityStamp,
            afterUnlink.SecurityStamp);

        var remaining = await fixture.Users.GetLoginsAsync(
            await fixture.ReloadUserAsync(user.Id));

        Assert.Single(remaining);

        Assert.Contains(
            remaining[0].LoginProvider,
            new[] { "Google", "Microsoft" });

        // A fresh authenticated session must still be unable
        // to remove the account's final authentication method.
        var refreshedUser = await fixture.ReloadUserAsync(user.Id);

        var refreshedSession = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, refreshedUser);

        using var verificationScope = fixture.CreateIndependentScope();

        var verificationService = verificationScope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationAccountManagementService>();

        var lastMethodResult = await verificationService.UnlinkAsync(
            user.Id,
            remaining[0].LoginProvider,
            refreshedSession.Id,
            refreshedUser.SecurityStamp!,
            CancellationToken.None);

        Assert.Equal(
            ExternalAuthenticationUnlinkResult.LastAuthenticationMethod,
            lastMethodResult);

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.ExternalLoginUnlinked)
            .ToListAsync();

        Assert.Single(events);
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

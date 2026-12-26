using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.ExternalAuthentication;

public sealed class ExternalAuthenticationCallbackTests
{
    private const string TestEndpoint =
        "/__test/external-authentication/temporary-cookie";

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Complete_SignsInLinkedAccount_AndConsumesOperation(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableExternalAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("callback-signin");

        var (issuer, subject) = await AddExternalLoginAsync(
            fixture, user, provider);

        var challenge = await PrepareChallengeAsync(
            fixture,
            provider,
            ExternalAuthenticationPurpose.SignIn,
            "/dashboard",
            true,
            issuer,
            subject);

        try
        {
            var response = await fixture.Client.GetAsync(
                "/api/auth/external/complete");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var callbackRedirect = new Uri((response.Headers.Location?.AbsoluteUri)!.ToString()!);
            Assert.Equal(
                "https://localhost:5173/dashboard",
                callbackRedirect.GetLeftPart(UriPartial.Path));
            Assert.Matches(
                @"^#nexaflow-session=[0-9a-f]{32}$",
                callbackRedirect.Fragment);

            Assert.True(await fixture.Db.AccountSessions
                .AnyAsync(x => x.UserId == user.Id));

            var operation = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == challenge.OperationId);

            Assert.NotNull(operation.ConsumedAt);
        }
        finally
        {
            await DeleteOperationAsync(fixture, challenge.OperationId);
        }
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Complete_LinksIdentityToOriginalAuthenticatedSession(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableExternalAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("callback-link");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var issuer = GetIssuer(provider);
        var subject = Guid.NewGuid().ToString("N");

        var challenge = await PrepareChallengeAsync(
            fixture,
            provider,
            ExternalAuthenticationPurpose.LinkAccount,
            "/account",
            false,
            issuer,
            subject,
            user.Id,
            session.Id,
            user.SecurityStamp);

        try
        {
            var response = await fixture.Client.GetAsync(
                "/api/auth/external/complete");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Equal(
                "https://localhost:5173/account",
                response.Headers.Location?.AbsoluteUri);

            var refreshedUser =
                await fixture.ReloadUserAsync(user.Id);

            var logins = await fixture.Users.GetLoginsAsync(
                refreshedUser);

            Assert.Contains(
                logins,
                login => login.LoginProvider == provider);

            Assert.True(await fixture.Db.AccountSecurityEvents
                .AsNoTracking()
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityEventType.ExternalLoginLinked &&
                    item.SessionId == session.Id));

            var operation = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == challenge.OperationId);

            Assert.NotNull(operation.ConsumedAt);
        }
        finally
        {
            await DeleteOperationAsync(fixture, challenge.OperationId);
        }
    }

    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public async Task Complete_RejectsWrongBrowserBinding(
        string provider)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableExternalAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var challenge = await PrepareChallengeAsync(
            fixture,
            provider,
            ExternalAuthenticationPurpose.SignIn,
            "/dashboard",
            false,
            GetIssuer(provider),
            Guid.NewGuid().ToString("N"),
            browserBindingOverride: "incorrect-browser-binding");

        try
        {
            var response = await fixture.Client.GetAsync(
                "/api/auth/external/complete");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Equal(
                "https://localhost:5173/login?externalAuthentication=failed",
                response.Headers.Location?.AbsoluteUri);

            var operation = await fixture.Db.ExternalAuthenticationOperations
                .AsNoTracking()
                .SingleAsync(x => x.Id == challenge.OperationId);

            Assert.Null(operation.ConsumedAt);
        }
        finally
        {
            await DeleteOperationAsync(fixture, challenge.OperationId);
        }
    }

    private static async Task<(string Issuer, string Subject)>
        AddExternalLoginAsync(
            AuthenticationTestFixture fixture,
            ApplicationUser user,
            string provider)
    {
        var issuer = GetIssuer(provider);
        var subject = Guid.NewGuid().ToString("N");

        Assert.True(
            ExternalAuthenticationIdentityKey.TryCreate(
                provider, issuer, subject, out var key));

        var result = await fixture.Users.AddLoginAsync(
            user,
            new UserLoginInfo(provider, key, provider));

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(x => x.Code)));

        return (issuer, subject);
    }

    private static async Task<PreparedChallenge> PrepareChallengeAsync(
        AuthenticationTestFixture fixture,
        string provider,
        ExternalAuthenticationPurpose purpose,
        string returnPath,
        bool rememberMe,
        string issuer,
        string subject,
        string? userId = null,
        Guid? sessionId = null,
        string? securityStamp = null,
        string? browserBindingOverride = null)
    {
        using var scope = fixture.CreateIndependentScope();

        var operationIssuer = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationOperationIssuer>();

        var ticketService = scope.ServiceProvider
            .GetRequiredService<ExternalAuthenticationStartTicketService>();

        var issued = await operationIssuer.IssueAsync(
            provider,
            purpose,
            rememberMe,
            returnPath,
            CancellationToken.None,
            userId,
            sessionId,
            securityStamp);

        var ticket = new ExternalAuthenticationStartTicket(
            issued.OperationId,
            provider,
            issued.State,
            purpose,
            rememberMe,
            returnPath);

        var protectedTicket = ticketService.Protect(ticket);

        using var response = await fixture.Client.PostAsJsonAsync(
            TestEndpoint,
            new ExternalAuthenticationTestCookieRequest(
                issued.OperationId,
                browserBindingOverride ?? issued.BrowserBinding,
                protectedTicket,
                issuer,
                subject,
                issued.ExpiresAt));

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var cookies = response.Headers.GetValues("Set-Cookie").ToArray();

        Assert.Contains(
            cookies,
            value => value.StartsWith(
                "__Host-NexaFlow.External=",
                StringComparison.Ordinal));

        Assert.DoesNotContain(
            cookies,
            value => value.StartsWith(
                "__Host-NexaFlow.Auth=",
                StringComparison.Ordinal));

        return new PreparedChallenge(issued.OperationId);
    }

    private static string GetIssuer(string provider)
    {
        return provider switch
        {
            "Google" => "https://accounts.google.com",
            "Microsoft" =>
                "https://login.microsoftonline.com/test-tenant/v2.0",
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };
    }

    private static async Task DeleteOperationAsync(
        AuthenticationTestFixture fixture,
        Guid operationId)
    {
        await fixture.Db.ExternalAuthenticationOperations
            .Where(x => x.Id == operationId)
            .ExecuteDeleteAsync();
    }

    private sealed record PreparedChallenge(Guid OperationId);
}

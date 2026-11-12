
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class TestAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "NexaFlow.Test";

    public const string UserIdHeader = "X-NexaFlow-Test-UserId";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(
                UserIdHeader,
                out var values))
        {
            return Task.FromResult(
                AuthenticateResult.NoResult());
        }

        if (values.Count != 1)
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Invalid test identity."));
        }

        var userId = values.ToString();

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 128 ||
            userId != userId.Trim())
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Invalid test identity."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, "Integration Test User")
        };

        var identity = new ClaimsIdentity(
            claims,
            SchemeName);

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal,
            SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }
}

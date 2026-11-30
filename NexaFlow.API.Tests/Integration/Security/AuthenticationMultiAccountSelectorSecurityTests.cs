using System.Net;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountSelectorSecurityTests
{
    [Theory]
    [InlineData("invalid")]
    [InlineData("00000000000000000000000000000000")]
    [InlineData("uppercase")]
    [InlineData("hyphenated")]
    [InlineData("duplicate")]
    [InlineData("combined")]
    public async Task Me_RejectsMalformedSelectorWithoutFallback(
        string mode)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync(
            "multi-selector-security");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = fixture.SelectedSessionId!;

        fixture.ClearSessionSelection();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        var values = mode switch
        {
            "uppercase" => new[] { session.ToUpperInvariant() },
            "hyphenated" => new[]
            {
                Guid.ParseExact(session, "N").ToString("D")
            },
            "duplicate" => new[] { session, session },
            "combined" => new[] { $"{session},{session}" },
            _ => new[] { mode }
        };

        if (mode == "uppercase" &&
            values[0] == session)
        {
            values[0] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
        }

        request.Headers.TryAddWithoutValidation(
            AccountSessionSelector.HeaderName,
            values);

        using var rejected = await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            rejected.StatusCode);

        fixture.SelectSession(session);

        using var valid = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
    }
}

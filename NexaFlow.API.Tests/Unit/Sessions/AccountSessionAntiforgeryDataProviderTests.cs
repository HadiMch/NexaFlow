using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionAntiforgeryDataProviderTests
{
    private readonly AccountSessionAntiforgeryDataProvider
        _provider = new();

    private static DefaultHttpContext CreateAuthenticatedContext(
        Guid? sessionId = null,
        string userId = "account-a")
    {
        var context = new DefaultHttpContext();

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId)
                },
                "TestAuthentication"));

        if (sessionId.HasValue)
        {
            AccountSessionAuthenticatedContext.SetSessionId(
                context,
                sessionId.Value);
        }

        return context;
    }

    [Fact]
    public void AnonymousToken_IsValidForAnonymousRequest()
    {
        var context = new DefaultHttpContext();

        var data = _provider.GetAdditionalData(context);

        Assert.True(
            _provider.ValidateAdditionalData(context, data));
    }

    [Fact]
    public void SessionToken_IsValidForMatchingSession()
    {
        var sessionId = Guid.NewGuid();

        var first =
            CreateAuthenticatedContext(sessionId);

        var second =
            CreateAuthenticatedContext(sessionId);

        Assert.True(
            _provider.ValidateAdditionalData(
                second,
                _provider.GetAdditionalData(first)));
    }

    [Fact]
    public void SessionToken_RejectsDifferentSessionOfSameAccount()
    {
        var first =
            CreateAuthenticatedContext(Guid.NewGuid());

        var second =
            CreateAuthenticatedContext(Guid.NewGuid());

        Assert.False(
            _provider.ValidateAdditionalData(
                second,
                _provider.GetAdditionalData(first)));
    }

    [Fact]
    public void SessionToken_RejectsDifferentAccountSession()
    {
        var first = CreateAuthenticatedContext(
            Guid.NewGuid(),
            "account-a");

        var second = CreateAuthenticatedContext(
            Guid.NewGuid(),
            "account-b");

        Assert.False(
            _provider.ValidateAdditionalData(
                second,
                _provider.GetAdditionalData(first)));
    }

    [Fact]
    public void AnonymousToken_IsRejectedAfterAuthentication()
    {
        var data = _provider.GetAdditionalData(
            new DefaultHttpContext());

        Assert.False(
            _provider.ValidateAdditionalData(
                CreateAuthenticatedContext(Guid.NewGuid()),
                data));
    }

    [Fact]
    public void SessionToken_IsRejectedAfterLogout()
    {
        var data = _provider.GetAdditionalData(
            CreateAuthenticatedContext(Guid.NewGuid()));

        Assert.False(
            _provider.ValidateAdditionalData(
                new DefaultHttpContext(),
                data));
    }

    [Fact]
    public void GetAdditionalData_RejectsUnvalidatedAuthentication()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _provider.GetAdditionalData(
                CreateAuthenticatedContext()));
    }

    [Fact]
    public void ValidateAdditionalData_RejectsUnvalidatedAuthentication()
    {
        Assert.False(
            _provider.ValidateAdditionalData(
                CreateAuthenticatedContext(),
                "anonymous:v1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("anonymous:v2")]
    [InlineData("session:v1:invalid")]
    public void ValidateAdditionalData_RejectsMalformedData(
        string value)
    {
        Assert.False(
            _provider.ValidateAdditionalData(
                new DefaultHttpContext(),
                value));
    }

    [Fact]
    public void RequestSelector_CannotSubstituteForValidatedSession()
    {
        var sessionId = Guid.NewGuid();

        var trusted =
            CreateAuthenticatedContext(sessionId);

        var untrusted =
            CreateAuthenticatedContext();

        untrusted.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("N");

        Assert.False(
            _provider.ValidateAdditionalData(
                untrusted,
                _provider.GetAdditionalData(trusted)));
    }

    [Fact]
    public void AnonymousRequest_RejectsUnexpectedAuthenticatedContext()
    {
        var context = new DefaultHttpContext();

        AccountSessionAuthenticatedContext.SetSessionId(
            context,
            Guid.NewGuid());

        Assert.False(
            _provider.ValidateAdditionalData(
                context,
                "anonymous:v1"));

        Assert.Throws<InvalidOperationException>(() =>
            _provider.GetAdditionalData(context));
    }
}

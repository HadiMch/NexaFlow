using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionTicketBindingTests
{
    private static DefaultHttpContext CreateContext(
        Guid sessionId)
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("N");

        return context;
    }

    private static AuthenticationProperties CreateProperties(
        Guid sessionId)
    {
        var properties = new AuthenticationProperties();

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] =
            sessionId.ToString("D");

        return properties;
    }

    [Fact]
    public void IsValid_AcceptsMatchingSessionAndTicket()
    {
        var sessionId = Guid.NewGuid();

        Assert.True(
            AccountSessionTicketBinding.IsValid(
                CreateContext(sessionId),
                CreateProperties(sessionId)));
    }

    [Fact]
    public void IsValid_RejectsTicketFromDifferentSession()
    {
        Assert.False(
            AccountSessionTicketBinding.IsValid(
                CreateContext(Guid.NewGuid()),
                CreateProperties(Guid.NewGuid())));
    }

    [Fact]
    public void IsValid_RejectsMissingSelector()
    {
        Assert.False(
            AccountSessionTicketBinding.IsValid(
                new DefaultHttpContext(),
                CreateProperties(Guid.NewGuid())));
    }

    [Fact]
    public void IsValid_RejectsMissingTicketProperties()
    {
        Assert.False(
            AccountSessionTicketBinding.IsValid(
                CreateContext(Guid.NewGuid()),
                null));
    }

    [Fact]
    public void IsValid_RejectsMissingTicketSession()
    {
        Assert.False(
            AccountSessionTicketBinding.IsValid(
                CreateContext(Guid.NewGuid()),
                new AuthenticationProperties()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void IsValid_RejectsInvalidTicketSession(
        string value)
    {
        var properties = new AuthenticationProperties();

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] = value;

        Assert.False(
            AccountSessionTicketBinding.IsValid(
                CreateContext(Guid.NewGuid()),
                properties));
    }

    [Fact]
    public void IsValid_RejectsDuplicateSelectors()
    {
        var sessionId = Guid.NewGuid();
        var context = CreateContext(sessionId);

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            new[]
            {
                sessionId.ToString("N"),
                sessionId.ToString("N")
            };

        Assert.False(
            AccountSessionTicketBinding.IsValid(
                context,
                CreateProperties(sessionId)));
    }

    [Fact]
    public void IsValid_RejectsMalformedSelector()
    {
        var sessionId = Guid.NewGuid();
        var context = CreateContext(sessionId);

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("D");

        Assert.False(
            AccountSessionTicketBinding.IsValid(
                context,
                CreateProperties(sessionId)));
    }
}

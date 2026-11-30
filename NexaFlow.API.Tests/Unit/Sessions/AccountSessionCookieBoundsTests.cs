using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieBoundsTests
{
    private static string? Retrieve(
        string value,
        string? firstChunk = null,
        string? secondChunk = null)
    {
        var sessionId = Guid.NewGuid();
        var name = AccountSessionSelector.GetCookieName(sessionId);
        var context = new DefaultHttpContext();

        var cookies = $"{name}={value}";

        if (firstChunk is not null)
        {
            cookies += $"; {name}C1={firstChunk}";
        }

        if (secondChunk is not null)
        {
            cookies += $"; {name}C2={secondChunk}";
        }

        context.Request.Headers.Cookie = cookies;

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("N");

        return new AccountSessionCookieManager()
            .GetRequestCookie(
                context,
                "__Host-NexaFlow.Auth");
    }

    [Theory]
    [InlineData("chunks-0")]
    [InlineData("chunks-5")]
    [InlineData("chunks-999999")]
    [InlineData("chunks-2147483647")]
    [InlineData("chunks-2147483648")]
    [InlineData("chunks--1")]
    [InlineData("chunks-+1")]
    [InlineData("chunks-01")]
    [InlineData("chunks-invalid")]
    [InlineData("chunks-")]
    public void Retrieval_RejectsInvalidChunkMetadata(
        string value)
    {
        Assert.Null(Retrieve(value));
    }

    [Fact]
    public void Retrieval_RejectsMissingFirstChunk()
    {
        Assert.Null(
            Retrieve("chunks-2", null, "second"));
    }

    [Fact]
    public void Retrieval_RejectsMissingSecondChunk()
    {
        Assert.Null(
            Retrieve("chunks-2", "first"));
    }

    [Fact]
    public void Retrieval_RejectsEmptyChunk()
    {
        Assert.Null(
            Retrieve("chunks-2", "first", ""));
    }

    [Fact]
    public void Retrieval_RejectsOversizedUnchunkedTicket()
    {
        Assert.Null(
            Retrieve(new string(
                'a',
                AccountSessionCookieBounds.MaximumChunkLength + 1)));
    }

    [Fact]
    public void Retrieval_RejectsOversizedChunk()
    {
        Assert.Null(
            Retrieve(
                "chunks-2",
                new string(
                    'a',
                    AccountSessionCookieBounds.MaximumChunkLength + 1),
                "second"));
    }

    [Fact]
    public void Retrieval_AcceptsNormalTicket()
    {
        Assert.Equal(
            "protected-ticket",
            Retrieve("protected-ticket"));
    }

    [Fact]
    public void Retrieval_AcceptsCompleteChunkedTicket()
    {
        Assert.Equal(
            "firstsecond",
            Retrieve("chunks-2", "first", "second"));
    }
}

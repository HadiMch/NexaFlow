using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionRequestSelectorTests
{
    [Fact]
    public void TryGetSessionId_AcceptsSingleValidHeader()
    {
        var context = new DefaultHttpContext();
        var expected = Guid.NewGuid();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            expected.ToString("N");

        Assert.True(
            AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TryGetSessionId_RejectsMissingHeader()
    {
        var context = new DefaultHttpContext();

        Assert.False(
            AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(Guid.Empty, actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("00000000000000000000000000000000")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void TryGetSessionId_RejectsInvalidHeader(
        string value)
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] = value;

        Assert.False(
            AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(Guid.Empty, actual);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TryGetSessionId_RejectsDuplicateHeaders(
        bool sameIdentifier)
    {
        var context = new DefaultHttpContext();

        var first = Guid.NewGuid().ToString("N");
        var second = sameIdentifier
            ? first
            : Guid.NewGuid().ToString("N");

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            new StringValues(new[] { first, second });

        Assert.False(
            AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(Guid.Empty, actual);
    }

    [Fact]
    public void TryGetSessionId_RejectsCombinedHeader()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            $"{Guid.NewGuid():N},{Guid.NewGuid():N}";

        Assert.False(
            AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(Guid.Empty, actual);
    }
}

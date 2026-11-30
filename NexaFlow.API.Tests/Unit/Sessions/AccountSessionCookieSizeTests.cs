using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieSizeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(1500)]
    [InlineData(3799)]
    [InlineData(3800)]
    [InlineData(3801)]
    [InlineData(7600)]
    [InlineData(7601)]
    [InlineData(11401)]
    [InlineData(15200)]
    public void Calculate_MatchesActualCookieSize(
        int ticketLength)
    {
        var context = new DefaultHttpContext();
        var sessionId = Guid.NewGuid();

        AccountSessionCookieWriter.Append(
            context,
            AccountSessionSelector.GetCookieName(sessionId),
            new string('a', ticketLength),
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Path = "/",
                SameSite = SameSiteMode.Lax
            });

        var actual = context.Response.Headers.SetCookie
            .Select(cookie => cookie!.Split(';', 2)[0])
            .Sum(cookie => cookie.Length + 2);

        Assert.Equal(
            actual,
            AccountSessionCookieSize.Calculate(
                sessionId,
                ticketLength));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(15201)]
    [InlineData(int.MaxValue)]
    public void Calculate_RejectsInvalidTicketLength(
        int ticketLength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AccountSessionCookieSize.Calculate(
                Guid.NewGuid(),
                ticketLength));
    }

    [Fact]
    public void Calculate_RejectsEmptySessionIdentifier()
    {
        Assert.Throws<ArgumentException>(() =>
            AccountSessionCookieSize.Calculate(
                Guid.Empty,
                1500));
    }
}

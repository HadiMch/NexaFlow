using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationPersistentCookieTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Login_IssuesRequestedCookiePersistence(
        bool? rememberMe,
        bool expectedPersistent)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-cookie");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!,
            rememberMe: rememberMe);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(expectedPersistent, session.IsPersistent);

        Assert.Equal(
            expectedPersistent
                ? TimeSpan.FromDays(30)
                : TimeSpan.FromHours(8),
            session.ExpiresAt - session.CreatedAt);

        var cookies = login.Headers.GetValues("Set-Cookie")
            .Where(value => value.StartsWith(
                "__Host-NexaFlow.Auth.",
                StringComparison.Ordinal))
            .Select(value => SetCookieHeaderValue.Parse(value))
            .ToArray();

        Assert.NotEmpty(cookies);

        foreach (var cookie in cookies)
        {
            Assert.True(cookie.HttpOnly);
            Assert.True(cookie.Secure);
            Assert.Equal("/", cookie.Path.ToString());
            Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
            Assert.False(cookie.Domain.HasValue);

            if (expectedPersistent)
            {
                Assert.True(cookie.Expires.HasValue);

                var difference = (
                    cookie.Expires.Value -
                    new DateTimeOffset(session.ExpiresAt))
                    .Duration();

                Assert.True(difference < TimeSpan.FromSeconds(2));
            }
            else
            {
                Assert.Null(cookie.Expires);
            }

            Assert.Null(cookie.MaxAge);
        }
    }
}

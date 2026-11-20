
using System.Net;
using Xunit.Abstractions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationQueryCountTests(
    ITestOutputHelper output)
{
    [Fact]
    public async Task AuthenticatedRequests_ReportDatabaseQueryCounts()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "auth-query-count");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Anonymous requests must not execute authenticated
        // user-validation queries.
        using (var anonymousClient = fixture.CreateCookieReplayClient())
        {
            fixture.QueryCounter.Reset();

            using var anonymousResponse =
                await anonymousClient.GetAsync("/api/auth/me");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                anonymousResponse.StatusCode);

            var anonymousQueries = fixture.QueryCounter.Count;

            output.WriteLine(
                $"Anonymous request: {anonymousQueries} reader commands");

            Assert.Equal(0, anonymousQueries);
        }

        var counts = new List<long>();

        for (var i = 1; i <= 5; i++)
        {
            fixture.QueryCounter.Reset();

            using var response = await fixture.Client.GetAsync(
                "/api/auth/me");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var count = fixture.QueryCounter.Count;

            counts.Add(count);

            output.WriteLine(
                $"Request {i}: {count} reader commands");

            foreach (var category in fixture.QueryCounter.CommandCategories)
            {
                output.WriteLine($"  - {category}");
            }
        }

        Assert.All(counts, count => Assert.True(
            count > 0,
            "Authenticated requests should execute database queries."));

        output.WriteLine(
            $"Average reader commands: {counts.Average():F2}");
    }
}


using System.Net;
using Xunit.Abstractions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationQueryCountTests(
    ITestOutputHelper output)
{
    private const long MaximumAuthenticatedReaderCommands = 5;

    [Fact]
    public async Task AuthenticatedRequests_StayWithinDatabaseQueryBudget()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "auth-query-count");

        await fixture.CreateWorkspaceAsync(user);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Anonymous requests must not execute authenticated queries.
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
            var categories = fixture.QueryCounter.CommandCategories;

            counts.Add(count);

            output.WriteLine(
                $"Request {i}: {count} reader commands");

            foreach (var category in categories)
            {
                output.WriteLine($"  - {category}");
            }

            Assert.InRange(
                count,
                1,
                MaximumAuthenticatedReaderCommands);

            Assert.Equal(count, (long)categories.Count);

            Assert.DoesNotContain("Other query", categories);

            Assert.Single(categories, category => category == "Account sessions");
        }

        output.WriteLine(
            $"Average reader commands: {counts.Average():F2}");

        output.WriteLine(
            $"Maximum allowed: {MaximumAuthenticatedReaderCommands}");
    }
}

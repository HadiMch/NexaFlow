using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestEnumerationTests
{
    private const string Endpoint =
        "/api/account/password-reset/request";

    [Fact]
    public async Task DifferentAccountStates_ReturnIdenticalResponses()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var active = await fixture.CreateUserAsync(
            "reset-enumeration-active");

        var inactive = await fixture.CreateUserAsync(
            "reset-enumeration-inactive",
            isActive: false);

        var unconfirmed = await fixture.CreateUserAsync(
            "reset-enumeration-unconfirmed",
            emailConfirmed: false);

        var unknown = $"{Guid.NewGuid():N}@example.com";

        var emails = new[]
        {
            active.Email!,
            inactive.Email!,
            unconfirmed.Email!,
            unknown
        };

        var responses = new List<string>();
        var csrf = await fixture.GetCsrfAsync();

        foreach (var email in emails)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint, csrf, new { Email = email });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);

            Assert.True(response.Headers.CacheControl?.NoStore);

            responses.Add(
                await response.Content.ReadAsStringAsync());
        }

        Assert.Single(responses.Distinct());

        Assert.Contains(
            "If an eligible account exists",
            responses[0]);

        foreach (var email in emails)
        {
            Assert.DoesNotContain(email, responses[0]);
        }

        var userIds = new[]
        {
            active.Id,
            inactive.Id,
            unconfirmed.Id
        };

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => userIds.Contains(item.UserId)));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task RepeatedSubmission_ReturnsSamePublicResponse()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var user = await fixture.CreateUserAsync(
            "reset-enumeration-repeat");

        var csrf = await fixture.GetCsrfAsync();

        using var first = await fixture.PostWithCsrfAsync(
            Endpoint, csrf, new { user.Email });

        using var second = await fixture.PostWithCsrfAsync(
            Endpoint, csrf, new { user.Email });

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);

        Assert.Equal(
            await first.Content.ReadAsStringAsync(),
            await second.Content.ReadAsStringAsync());

        Assert.Empty(fixture.EmailSender.Messages);
    }
}

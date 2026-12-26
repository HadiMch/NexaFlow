using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePreferenceAndDepartureHttpTests
{
    [Theory]
    [InlineData("owner", HttpStatusCode.NoContent)]
    [InlineData("admin", HttpStatusCode.NoContent)]
    [InlineData("member", HttpStatusCode.NoContent)]
    [InlineData("outsider", HttpStatusCode.Forbidden)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    public async Task Preference_EnforcesAuthorizationAndCsrf(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("preference-owner");
        var actor = await fixture.CreateUserAsync("preference-actor");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        if (scenario is "admin" or "member")
        {
            await AddMemberAsync(
                fixture, workspace.Id, actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);
        }

        var current = scenario is "admin" or "member" or "outsider"
            ? actor
            : owner;

        string? csrf = scenario == "anonymous"
            ? null
            : await LoginAsync(fixture, current.Email!);

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var response = await SendAsync(
            fixture,
            HttpMethod.Put,
            $"/api/workspaces/preference/{workspace.Id}",
            csrf);

        Assert.Equal(expected, response.StatusCode);

        var stored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == current.Id);

        Assert.Equal(
            expected == HttpStatusCode.NoContent
                ? (Guid?)workspace.Id
                : null,
            stored.PreferredWorkspaceId);
    }

    [Theory]
    [InlineData("owner", HttpStatusCode.Forbidden)]
    [InlineData("admin", HttpStatusCode.NoContent)]
    [InlineData("member", HttpStatusCode.NoContent)]
    [InlineData("outsider", HttpStatusCode.Forbidden)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("missing-csrf", HttpStatusCode.BadRequest)]
    [InlineData("invalid-csrf", HttpStatusCode.BadRequest)]
    public async Task Departure_EnforcesAuthorizationAndCsrf(
        string scenario,
        HttpStatusCode expected)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("departure-owner");
        var actor = await fixture.CreateUserAsync("departure-actor");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var hasMembership = scenario is
            "admin" or "member" or "missing-csrf" or "invalid-csrf";

        if (hasMembership)
        {
            await AddMemberAsync(
                fixture, workspace.Id, actor.Id,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);
        }

        var current = scenario == "owner" ? owner : actor;

        string? csrf = scenario == "anonymous"
            ? null
            : await LoginAsync(fixture, current.Email!);

        csrf = scenario switch
        {
            "missing-csrf" => null,
            "invalid-csrf" => "invalid-token",
            _ => csrf
        };

        using var response = await SendAsync(
            fixture,
            HttpMethod.Delete,
            $"/api/workspaces/{workspace.Id}/membership",
            csrf);

        Assert.Equal(expected, response.StatusCode);

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == owner.Id &&
                      member.Role == WorkspaceRole.Owner));

        Assert.Equal(
            hasMembership && expected != HttpStatusCode.NoContent,
            await fixture.Db.WorkspaceMemberships.AnyAsync(
                member => member.WorkspaceId == workspace.Id &&
                          member.UserId == actor.Id));

        if (expected == HttpStatusCode.NoContent)
        {
            using var repeated = await SendAsync(
                fixture,
                HttpMethod.Delete,
                $"/api/workspaces/{workspace.Id}/membership",
                csrf);

            Assert.Equal(HttpStatusCode.Forbidden, repeated.StatusCode);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(
        AuthenticationTestFixture fixture,
        HttpMethod method,
        string endpoint,
        string? csrf)
    {
        using var request = new HttpRequestMessage(method, endpoint);

        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await fixture.Client.SendAsync(request);
    }
}
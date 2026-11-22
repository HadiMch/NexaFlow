
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceManagementTests
{
    [Fact]
    public async Task AnonymousUser_CannotAccessWorkspaces()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var listing = await fixture.Client.GetAsync(
            "/api/workspaces");

        Assert.Equal(HttpStatusCode.Unauthorized,
            listing.StatusCode);

        using var creation = await fixture.Client.PostAsJsonAsync(
            "/api/workspaces",
            new { Name = "Unauthorized Workspace" });

        Assert.Equal(HttpStatusCode.Unauthorized,
            creation.StatusCode);
    }

    [Fact]
    public async Task CreateWorkspace_AssignsCreatorOwnerRole()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "workspace-owner");

        var csrf = await LoginAndGetCsrfAsync(
            fixture, user.Email!);

        Guid? createdId = null;

        try
        {
            using var response = await PostWorkspaceAsync(
                fixture, csrf, "  Engineering Team  ");

            Assert.Equal(HttpStatusCode.Created,
                response.StatusCode);

            var created = await response.Content
                .ReadFromJsonAsync<WorkspaceResponseDto>();

            Assert.NotNull(created);
            createdId = created.Id;

            Assert.NotEqual(Guid.Empty, created.Id);
            Assert.Equal("Engineering Team", created.Name);
            Assert.Equal("Owner", created.Role);

            var membership = await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .SingleAsync(m =>
                    m.WorkspaceId == created.Id &&
                    m.UserId == user.Id);

            Assert.Equal(WorkspaceRole.Owner, membership.Role);

            using var listing = await fixture.Client.GetAsync(
                "/api/workspaces");

            Assert.Equal(HttpStatusCode.OK,
                listing.StatusCode);

            var workspaces = await listing.Content
                .ReadFromJsonAsync<List<WorkspaceResponseDto>>();

            Assert.NotNull(workspaces);
            Assert.Contains(workspaces, w =>
                w.Id == created.Id &&
                w.Name == "Engineering Team" &&
                w.Role == "Owner");
        }
        finally
        {
            if (createdId.HasValue)
            {
                await DeleteCreatedWorkspaceAsync(
                    fixture, createdId.Value);
            }
        }
    }

    [Fact]
    public async Task CreateWorkspace_RequiresValidCsrf()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "workspace-csrf");

        await LoginAndGetCsrfAsync(fixture, user.Email!);

        using var missing = await fixture.Client.PostAsJsonAsync(
            "/api/workspaces",
            new { Name = "Missing CSRF" });

        Assert.Equal(HttpStatusCode.BadRequest,
            missing.StatusCode);

        using var invalid = await PostWorkspaceAsync(
            fixture,
            "invalid-csrf-token",
            "Invalid CSRF");

        Assert.Equal(HttpStatusCode.BadRequest,
            invalid.StatusCode);

        Assert.False(await fixture.Db.Workspaces
            .AsNoTracking()
            .AnyAsync(w =>
                w.Name == "Missing CSRF" ||
                w.Name == "Invalid CSRF"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateWorkspace_RejectsBlankNames(
        string name)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "workspace-invalid");

        var csrf = await LoginAndGetCsrfAsync(
            fixture, user.Email!);

        using var response = await PostWorkspaceAsync(
            fixture, csrf, name);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateWorkspace_RejectsOverlongName()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "workspace-length");

        var csrf = await LoginAndGetCsrfAsync(
            fixture, user.Email!);

        using var response = await PostWorkspaceAsync(
            fixture, csrf, new string('A', 121));

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task ListWorkspaces_ExcludesOtherUsersWorkspaces()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync(
            "workspace-list-owner");

        var otherUser = await fixture.CreateUserAsync(
            "workspace-list-other");

        var privateWorkspace =
            await fixture.CreateWorkspaceAsync(owner);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, otherUser.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(
            "/api/workspaces");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var workspaces = await response.Content
            .ReadFromJsonAsync<List<WorkspaceResponseDto>>();

        Assert.NotNull(workspaces);
        Assert.DoesNotContain(workspaces,
            w => w.Id == privateWorkspace.Id);
    }

    private static async Task<string> LoginAndGetCsrfAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf, email);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return await fixture.GetCsrfAsync();
    }

    private static async Task<HttpResponseMessage>
        PostWorkspaceAsync(
            AuthenticationTestFixture fixture,
            string csrf,
            string name)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "/api/workspaces");

        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { Name = name });

        return await fixture.Client.SendAsync(request);
    }

    private static async Task DeleteCreatedWorkspaceAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId)
    {
        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.WorkspaceMemberships
            .Where(m => m.WorkspaceId == workspaceId)
            .ExecuteDeleteAsync();

        await fixture.Db.Workspaces
            .Where(w => w.Id == workspaceId)
            .ExecuteDeleteAsync();
    }
}


using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRenameTests
{
    [Theory]
    [InlineData(WorkspaceRole.Owner, HttpStatusCode.OK)]
    [InlineData(WorkspaceRole.Admin, HttpStatusCode.OK)]
    [InlineData(WorkspaceRole.Member, HttpStatusCode.Forbidden)]
    public async Task Rename_EnforcesRequiredRole(
        WorkspaceRole role,
        HttpStatusCode expectedStatus)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-role");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspace.Id &&
                m.UserId == user.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(m => m.Role, role));

        var csrf = await LoginAsync(fixture, user.Email!);

        var newName = $"Updated {Guid.NewGuid():N}";

        using var response = await PatchAsync(
            fixture, workspace.Id, csrf, newName);

        Assert.Equal(expectedStatus, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var storedName = await fixture.Db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspace.Id)
            .Select(w => w.Name)
            .SingleAsync();

        if (expectedStatus == HttpStatusCode.OK)
        {
            Assert.Equal(newName, storedName);

            var result = await response.Content
                .ReadFromJsonAsync<WorkspaceResponseDto>();

            Assert.NotNull(result);
            Assert.Equal(workspace.Id, result.Id);
            Assert.Equal(role.ToString(), result.Role);
            Assert.Equal(newName, result.Name);
        }
        else
        {
            Assert.NotEqual(newName, storedName);
        }
    }


    [Fact]
    public async Task Rename_AnonymousUser_IsUnauthorized()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.PatchAsJsonAsync(
            $"/api/workspaces/{Guid.NewGuid()}",
            new { Name = "Anonymous Rename" });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Rename_NonexistentWorkspace_IsForbidden()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-missing");

        var csrf = await LoginAsync(
            fixture, user.Email!);

        using var response = await PatchAsync(
            fixture,
            Guid.NewGuid(),
            csrf,
            "Unknown Workspace");

        // Do not reveal whether inaccessible workspace IDs exist.
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }


    [Fact]
    public async Task Rename_NonMember_IsForbidden()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync(
            "rename-owner");

        var outsider = await fixture.CreateUserAsync(
            "rename-outsider");

        var workspace =
            await fixture.CreateWorkspaceAsync(owner);

        var csrf = await LoginAsync(
            fixture, outsider.Email!);

        using var response = await PatchAsync(
            fixture,
            workspace.Id,
            csrf,
            "Unauthorized Rename");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var persistedName = await fixture.Db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspace.Id)
            .Select(w => w.Name)
            .SingleAsync();

        Assert.NotEqual(
            "Unauthorized Rename",
            persistedName);
    }

    [Fact]
    public async Task Rename_RequiresCsrf()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-csrf");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, WorkspaceRole.Owner);

        await LoginAsync(fixture, user.Email!);

        using var missing = await fixture.Client.PatchAsJsonAsync(
            $"/api/workspaces/{workspace.Id}",
            new { Name = "Missing CSRF" });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            missing.StatusCode);

        using var invalid = await PatchAsync(
            fixture,
            workspace.Id,
            "invalid-token",
            "Invalid CSRF");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalid.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rename_RejectsBlankName(string name)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-blank");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, WorkspaceRole.Owner);

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await PatchAsync(
            fixture, workspace.Id, csrf, name);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Rename_RejectsOverlongName()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-length");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, WorkspaceRole.Owner);

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await PatchAsync(
            fixture,
            workspace.Id,
            csrf,
            new string('A', 121));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Rename_RevokedMember_IsForbidden()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "rename-revoked");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, WorkspaceRole.Admin);

        var csrf = await LoginAsync(fixture, user.Email!);

        await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspace.Id &&
                m.UserId == user.Id)
            .ExecuteDeleteAsync();

        using var response = await PatchAsync(
            fixture, workspace.Id, csrf, "Revoked Rename");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static async Task<string> LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, email);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return await fixture.GetCsrfAsync();
    }

    private static async Task<HttpResponseMessage> PatchAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string csrf,
        string name)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/workspaces/{workspaceId}");

        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { Name = name });

        return await fixture.Client.SendAsync(request);
    }

    private static async Task SetRoleAsync(
        AuthenticationTestFixture fixture,
        Guid workspaceId,
        string userId,
        WorkspaceRole role)
    {
        var updated = await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(m => m.Role, role));

        Assert.Equal(1, updated);
        fixture.Db.ChangeTracker.Clear();
    }
}

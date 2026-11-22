
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberListingTests
{
    [Theory]
    [InlineData(WorkspaceRole.Owner, HttpStatusCode.OK)]
    [InlineData(WorkspaceRole.Admin, HttpStatusCode.OK)]
    [InlineData(WorkspaceRole.Member, HttpStatusCode.Forbidden)]
    public async Task GetMembers_EnforcesRequiredRole(
        WorkspaceRole role,
        HttpStatusCode expectedStatus)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "member-list-role");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, role);

        await LoginAsync(fixture, user.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/members");

        Assert.Equal(expectedStatus, response.StatusCode);

        if (expectedStatus == HttpStatusCode.OK)
        {
            var members = await response.Content
                .ReadFromJsonAsync<
                    List<WorkspaceMemberResponseDto>>();

            Assert.NotNull(members);

            Assert.Contains(members, m =>
                m.UserId == user.Id &&
                m.Email == user.Email &&
                m.Role == role.ToString());
        }
    }

    [Fact]
    public async Task GetMembers_NonMember_IsForbidden()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync(
            "member-list-owner");

        var outsider = await fixture.CreateUserAsync(
            "member-list-outsider");

        var workspace =
            await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture,
            workspace.Id,
            owner.Id,
            WorkspaceRole.Owner);

        await LoginAsync(fixture, outsider.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/members");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetMembers_Anonymous_IsUnauthorized()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{Guid.NewGuid()}/members");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetMembers_OnlyReturnsRequestedWorkspaceMembers()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync(
            "members-isolation-owner");

        var member = await fixture.CreateUserAsync(
            "members-isolation-member");

        var outsider = await fixture.CreateUserAsync(
            "members-isolation-outsider");

        var workspace =
            await fixture.CreateWorkspaceAsync(owner);

        var otherWorkspace =
            await fixture.CreateWorkspaceAsync(outsider);

        await SetRoleAsync(
            fixture,
            workspace.Id,
            owner.Id,
            WorkspaceRole.Owner);

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = member.Id,
                Role = WorkspaceRole.Member,
                CreatedAt = DateTime.UtcNow
            });

        await fixture.Db.SaveChangesAsync();

        await LoginAsync(fixture, owner.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/members");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var members = await response.Content
            .ReadFromJsonAsync<
                List<WorkspaceMemberResponseDto>>();

        Assert.NotNull(members);

        Assert.Equal(2, members.Count);

        Assert.Contains(members, m => m.UserId == owner.Id);
        Assert.Contains(members, m => m.UserId == member.Id);

        Assert.DoesNotContain(members,
            m => m.UserId == outsider.Id);

        Assert.NotEqual(workspace.Id, otherWorkspace.Id);
    }

    [Fact]
    public async Task GetMembers_DoesNotExposeSensitiveIdentityFields()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "members-sensitive");

        var workspace =
            await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture,
            workspace.Id,
            user.Id,
            WorkspaceRole.Owner);

        await LoginAsync(fixture, user.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/members");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(
            "passwordHash", json, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "securityStamp", json, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "concurrencyStamp", json, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "phoneNumber", json, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "twoFactorEnabled", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetMembers_InvalidWorkspaceId_IsBadRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "members-invalid-id");

        await LoginAsync(fixture, user.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{Guid.Empty}/members");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    private static async Task LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, email);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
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

using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpPaginationTests
{
    [Fact]
    public async Task Owner_CanRetrieveSeparatePages()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "http-pagination-owner");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        for (var index = 0; index < 5; index++)
        {
            helper.AddInvitation(
                fixture.Db,
                workspace.Id,
                owner.Id,
                $"http-pagination-{index}@example.com");
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        await LoginAsync(fixture, owner.Email!);

        var endpoint =
            $"/api/workspaces/{workspace.Id}/invitations";

        var first = await fixture.Client
            .GetFromJsonAsync<WorkspaceInvitationResponseDto[]>(
                $"{endpoint}?limit=3&offset=0");

        var second = await fixture.Client
            .GetFromJsonAsync<WorkspaceInvitationResponseDto[]>(
                $"{endpoint}?limit=3&offset=3");

        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.Equal(3, first.Length);
        Assert.Equal(2, second.Length);

        Assert.Empty(first.Select(item => item.Id)
            .Intersect(second.Select(item => item.Id)));
    }

    [Theory]
    [InlineData("offset=-1")]
    [InlineData("offset=100001")]
    [InlineData("offset=invalid")]
    [InlineData("limit=0")]
    [InlineData("limit=101")]
    [InlineData("limit=invalid")]
    public async Task InvalidPagination_ReturnsBadRequest(
        string query)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "http-invalid-pagination");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        await LoginAsync(fixture, owner.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/invitations?{query}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Outsider_CannotAccessAdditionalPages()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "http-pagination-security-owner");

        var outsider = await fixture.CreateUserAsync(
            "http-pagination-security-outsider");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        await LoginAsync(fixture, outsider.Email!);

        using var response = await fixture.Client.GetAsync(
            $"/api/workspaces/{workspace.Id}/invitations?offset=100");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}

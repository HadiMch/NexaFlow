using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceCreationInactiveAccountTests
{
    [Fact]
    public async Task InactiveAccount_CannotCreateWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "workspace-inactive-creation");

        await fixture.Db.Users
            .Where(item => item.Id == user.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    item => item.IsActive, false));

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<WorkspaceService>()
            .CreateAsync(
                user.Id,
                "Rejected workspace",
                CancellationToken.None);

        Assert.Null(result);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));
    }
}

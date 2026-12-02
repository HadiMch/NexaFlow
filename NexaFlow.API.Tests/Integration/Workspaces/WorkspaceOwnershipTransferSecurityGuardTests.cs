using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferSecurityGuardTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("changed-stamp", false)]
    [InlineData("inactive", false)]
    [InlineData("unconfirmed", false)]
    [InlineData("missing-stamp", false)]
    [InlineData("missing-user", false)]
    public async Task SecurityState_IsVerified(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "transfer-security");

        var stamp = user.SecurityStamp;
        var userId = user.Id;

        switch (scenario)
        {
            case "changed-stamp":
                await fixture.Db.Users
                    .Where(item => item.Id == user.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            item => item.SecurityStamp,
                            Guid.NewGuid().ToString()));
                break;
            case "inactive":
                await fixture.Db.Users
                    .Where(item => item.Id == user.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            item => item.IsActive, false));
                break;
            case "unconfirmed":
                await fixture.Db.Users
                    .Where(item => item.Id == user.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            item => item.EmailConfirmed, false));
                break;
            case "missing-stamp":
                stamp = null;
                break;
            case "missing-user":
                userId = Guid.NewGuid().ToString();
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service =
            new WorkspaceOwnershipTransferSecurityGuard(fixture.Db);

        Assert.Equal(expected,
            await service.IsCurrentAsync(userId, stamp));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var service =
            new WorkspaceOwnershipTransferSecurityGuard(fixture.Db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.IsCurrentAsync("user", "stamp"));
    }
}

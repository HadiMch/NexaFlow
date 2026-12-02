using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferLockTests
{
    [Fact]
    public async Task WithoutTransaction_Throws()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var service =
            new WorkspaceOwnershipTransferLockService(
                fixture.Db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AcquireAsync(
                Guid.NewGuid(), "owner", "recipient"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ParticipantMembership_IsRequired(
        bool hasMembership)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lock-owner");
        var recipient = await fixture.CreateUserAsync("lock-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        if (hasMembership)
        {
            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = recipient.Id,
                    Role = WorkspaceRole.Member
                });

            await fixture.Db.SaveChangesAsync();
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service =
            new WorkspaceOwnershipTransferLockService(
                fixture.Db);

        Assert.Equal(
            hasMembership,
            await service.AcquireAsync(
                workspace.Id, owner.Id, recipient.Id));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task MissingAccounts_AreRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service =
            new WorkspaceOwnershipTransferLockService(
                fixture.Db);

        Assert.False(await service.AcquireAsync(
            Guid.NewGuid(),
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString()));

        await transaction.RollbackAsync();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;
using NexaFlow.API.Tests.Integration.Workspaces;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountDeactivationOwnershipTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WorkspaceOwner_CannotDeactivate(
        bool pendingDeletion)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "deactivation-owner");

        using var scope = fixture.CreateIndependentScope();

        var workspace = await scope.ServiceProvider
            .GetRequiredService<WorkspaceService>()
            .CreateAsync(
                user.Id,
                "Protected workspace",
                CancellationToken.None);

        Assert.NotNull(workspace);

        try
        {
            if (pendingDeletion)
            {
                await WorkspaceLifecycleTestHelper.MarkPendingAsync(
                    fixture, workspace.Id, user.Id);
            }

            var session = await AccountMfaTestHelper
                .CreateSessionAsync(fixture, user);

            var account = await fixture.ReloadUserAsync(user.Id);
            var stamp = account.SecurityStamp;

            var result = await scope.ServiceProvider
                .GetRequiredService<AccountDeactivationService>()
                .DeactivateAsync(
                    user.Id,
                    session.Id,
                    stamp!,
                    AuthenticationTestFixture.Password,
                    null,
                    false,
                    CancellationToken.None);

            Assert.Equal(
                AccountDeactivationStatus.OwnsWorkspaces,
                result);

            account = await fixture.ReloadUserAsync(user.Id);

            Assert.True(account.IsActive);
            Assert.Equal(stamp, account.SecurityStamp);

            Assert.True(await fixture.Db.WorkspaceMemberships
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.WorkspaceId == workspace.Id &&
                    item.Role == WorkspaceRole.Owner));

            Assert.True(await fixture.Db.AccountSessions
                .AnyAsync(item =>
                    item.Id == session.Id &&
                    item.RevokedAt == null));

            Assert.False(await fixture.Db.AccountSecurityEvents
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityEventType.AccountDeactivated));
        }
        finally
        {
            await fixture.Db.WorkspaceMemberships
                .Where(item => item.WorkspaceId == workspace.Id)
                .ExecuteDeleteAsync();

            await fixture.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteDeleteAsync();

            fixture.Db.ChangeTracker.Clear();
        }
    }

    [Fact]
    public async Task ConcurrentWorkspaceCreationAndDeactivation_PreserveOwnershipInvariant()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "deactivation-ownership-race");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var account = await fixture.ReloadUserAsync(user.Id);
        var stamp = account.SecurityStamp;

        var gate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<WorkspaceResponseDto?> CreateWorkspaceAsync()
        {
            using var scope = fixture.CreateIndependentScope();
            await gate.Task;

            return await scope.ServiceProvider
                .GetRequiredService<WorkspaceService>()
                .CreateAsync(
                    user.Id,
                    "Concurrent race workspace",
                    CancellationToken.None);
        }

        async Task<AccountDeactivationStatus> DeactivateAsync()
        {
            using var scope = fixture.CreateIndependentScope();
            await gate.Task;

            return await scope.ServiceProvider
                .GetRequiredService<AccountDeactivationService>()
                .DeactivateAsync(
                    user.Id,
                    session.Id,
                    stamp!,
                    AuthenticationTestFixture.Password,
                    null,
                    false,
                    CancellationToken.None);
        }

        var creationTask = CreateWorkspaceAsync();
        var deactivationTask = DeactivateAsync();

        gate.SetResult(true);

        var workspace = await creationTask;
        var result = await deactivationTask;

        try
        {
            account = await fixture.ReloadUserAsync(user.Id);

            if (workspace is not null)
            {
                Assert.Equal(
                    AccountDeactivationStatus.OwnsWorkspaces,
                    result);

                Assert.True(account.IsActive);

                Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
                    item =>
                        item.UserId == user.Id &&
                        item.WorkspaceId == workspace.Id &&
                        item.Role == WorkspaceRole.Owner));
            }
            else
            {
                Assert.Equal(
                    AccountDeactivationStatus.Success,
                    result);

                Assert.False(account.IsActive);
            }
        }
        finally
        {
            if (workspace is not null)
            {
                await fixture.Db.WorkspaceMemberships
                    .Where(item => item.WorkspaceId == workspace.Id)
                    .ExecuteDeleteAsync();

                await fixture.Db.Workspaces
                    .Where(item => item.Id == workspace.Id)
                    .ExecuteDeleteAsync();
            }
        }
    }
}

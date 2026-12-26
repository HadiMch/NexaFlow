using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountWorkspaceLifecycleConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConcurrentWorkspaceCreationAndDeactivation_RespectsLockOrder(
        bool deactivationLocksFirst)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            deactivationLocksFirst
                ? "lifecycle-deactivation-first"
                : "lifecycle-workspace-first");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var account = await fixture.ReloadUserAsync(user.Id);
        var originalStamp = account.SecurityStamp!;

        var interceptor = fixture.AccountWorkspaceLifecycleConcurrency;

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        Task<WorkspaceResponseDto?> creationTask = null!;
        Task<AccountDeactivationStatus> deactivationTask = null!;

        interceptor.Arm();

        try
        {
            if (deactivationLocksFirst)
            {
                deactivationTask = DeactivateAsync();

                await interceptor.WaitForFirstLockAsync(timeout.Token);

                creationTask = CreateWorkspaceAsync();
            }
            else
            {
                creationTask = CreateWorkspaceAsync();

                await interceptor.WaitForFirstLockAsync(timeout.Token);

                deactivationTask = DeactivateAsync();
            }

            await interceptor.WaitForSecondAttemptAsync(timeout.Token);

            Assert.Equal(2, interceptor.LockAttempts);
            Assert.False(creationTask.IsCompleted);
            Assert.False(deactivationTask.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();
        }

        var workspace = await creationTask;
        var deactivation = await deactivationTask;

        try
        {
            account = await fixture.ReloadUserAsync(user.Id);

            var deactivationEvents =
                await fixture.Db.AccountSecurityEvents
                    .AsNoTracking()
                    .CountAsync(item =>
                        item.UserId == user.Id &&
                        item.Type ==
                            AccountSecurityEventType.AccountDeactivated);

            if (deactivationLocksFirst)
            {
                // Deactivation owns the lock first.
                Assert.Null(workspace);

                Assert.Equal(
                    AccountDeactivationStatus.Success,
                    deactivation);

                Assert.False(account.IsActive);
                Assert.NotEqual(originalStamp, account.SecurityStamp);

                Assert.True(await fixture.Db.AccountSessions
                    .AsNoTracking()
                    .AnyAsync(item =>
                        item.Id == session.Id &&
                        item.RevokedAt != null));

                Assert.False(await fixture.Db.WorkspaceMemberships
                    .AnyAsync(item => item.UserId == user.Id));

                Assert.Equal(1, deactivationEvents);
            }
            else
            {
                // Workspace creation owns the lock first.
                Assert.NotNull(workspace);

                Assert.Equal(
                    AccountDeactivationStatus.OwnsWorkspaces,
                    deactivation);

                Assert.True(account.IsActive);
                Assert.Equal(originalStamp, account.SecurityStamp);

                Assert.True(await fixture.Db.WorkspaceMemberships
                    .AnyAsync(item =>
                        item.UserId == user.Id &&
                        item.WorkspaceId == workspace!.Id &&
                        item.Role == WorkspaceRole.Owner));

                Assert.True(await fixture.Db.AccountSessions
                    .AsNoTracking()
                    .AnyAsync(item =>
                        item.Id == session.Id &&
                        item.RevokedAt == null));

                Assert.Equal(0, deactivationEvents);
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

                fixture.Db.ChangeTracker.Clear();
            }
        }

        async Task<WorkspaceResponseDto?> CreateWorkspaceAsync()
        {
            using var scope = fixture.CreateIndependentScope();

            return await scope.ServiceProvider
                .GetRequiredService<WorkspaceService>()
                .CreateAsync(
                    user.Id,
                    "Deterministic lifecycle concurrency workspace",
                    timeout.Token);
        }

        async Task<AccountDeactivationStatus> DeactivateAsync()
        {
            using var scope = fixture.CreateIndependentScope();

            return await scope.ServiceProvider
                .GetRequiredService<AccountDeactivationService>()
                .DeactivateAsync(
                    user.Id,
                    session.Id,
                    originalStamp,
                    AuthenticationTestFixture.Password,
                    null,
                    false,
                    timeout.Token);
        }
    }
}

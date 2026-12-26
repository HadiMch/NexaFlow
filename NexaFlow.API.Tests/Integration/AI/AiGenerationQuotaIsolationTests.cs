using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationQuotaIsolationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SharedQuotaCannotBeBypassed(
        bool sharedAccount)
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var userId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"quota-test-{userId}",
            Email = $"{userId}@example.com",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = "AI quota isolation test"
        };

        fixture.Db.Users.Add(user);
        fixture.Db.Workspaces.Add(workspace);

        await fixture.Db.SaveChangesAsync();

        try
        {
            var secondScope = sharedAccount
                ? new AiConversationScope(
                    fixture.Scope.UserId, workspace.Id)
                : new AiConversationScope(
                    user.Id, fixture.Scope.WorkspaceId);

            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    UserId = secondScope.UserId,
                    WorkspaceId = secondScope.WorkspaceId,
                    Role = WorkspaceRole.Member
                });

            await fixture.Db.SaveChangesAsync();
            fixture.Db.ChangeTracker.Clear();

            fixture.Settings.MaximumDailyGenerationsPerAccount =
                sharedAccount ? 1 : 100;

            fixture.Settings.MaximumDailyGenerationsPerWorkspace =
                sharedAccount ? 100 : 1;

            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

            var gate = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<bool> ReserveAsync(
                AiConversationScope scope)
            {
                using var independent =
                    fixture.CreateIndependentScope();

                var db = independent.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await gate.Task.WaitAsync(timeout.Token);

                return await new AiConversationMutationTransaction(db)
                    .ExecuteAsync(
                        scope,
                        async () =>
                        {
                            var reservation =
                                new AiGenerationUsageReservationService(
                                    db, fixture.Clock,
                                    fixture.Configuration);

                            var accepted =
                                await reservation.TryReserveAsync(
                                    scope,
                                    Guid.NewGuid(),
                                    Guid.NewGuid(),
                                    Guid.NewGuid(),
                                    false,
                                    timeout.Token);

                            if (accepted)
                            {
                                await db.SaveChangesAsync(
                                    timeout.Token);
                            }

                            return accepted;
                        },
                        false,
                        timeout.Token);
            }

            var first = ReserveAsync(fixture.Scope);
            var second = ReserveAsync(secondScope);

            gate.SetResult();

            var results = await Task.WhenAll(first, second);

            Assert.Single(results, result => result);
        }
        finally
        {
            fixture.Db.ChangeTracker.Clear();

            await fixture.Db.Set<AiGenerationUsage>()
                .Where(item =>
                    item.UserId == user.Id ||
                    item.WorkspaceId == workspace.Id)
                .ExecuteDeleteAsync();

            await fixture.Db.WorkspaceMemberships
                .Where(item =>
                    item.UserId == user.Id ||
                    item.WorkspaceId == workspace.Id)
                .ExecuteDeleteAsync();

            await fixture.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteDeleteAsync();

            await fixture.Db.Users
                .Where(item => item.Id == user.Id)
                .ExecuteDeleteAsync();
        }
    }
}

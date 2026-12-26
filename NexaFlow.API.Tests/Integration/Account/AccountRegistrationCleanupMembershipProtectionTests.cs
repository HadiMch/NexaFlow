using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupMembershipProtectionTests
{
    [Theory]
    [InlineData(WorkspaceRole.Owner)]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Member)]
    public async Task ExistingMembership_ProtectsAccount(
        WorkspaceRole role)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = "Synthetic cleanup protection workspace",
            CreatedAt = DateTime.UtcNow
        };

        test.Db.Workspaces.Add(workspace);

        test.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = user.Id,
                Role = role,
                CreatedAt = DateTime.UtcNow
            });

        try
        {
            await test.Db.SaveChangesAsync();

            test.Db.ChangeTracker.Clear();

            var now = user.CreatedAt.AddHours(
                test.Settings.UnverifiedAccountRetentionHours + 1);

            Assert.False(
                await AccountRegistrationCleanupEligibility
                    .Query(
                        test.Db,
                        now,
                        test.Settings.UnverifiedAccountRetentionHours)
                    .AnyAsync(item => item.Id == user.Id));

            Assert.True(await test.Db.WorkspaceMemberships
                .AnyAsync(item =>
                    item.UserId == user.Id &&
                    item.WorkspaceId == workspace.Id));
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            await test.Db.WorkspaceMemberships
                .Where(item =>
                    item.WorkspaceId == workspace.Id)
                .ExecuteDeleteAsync();

            await test.Db.Workspaces
                .Where(item =>
                    item.Id == workspace.Id)
                .ExecuteDeleteAsync();
        }
    }
}

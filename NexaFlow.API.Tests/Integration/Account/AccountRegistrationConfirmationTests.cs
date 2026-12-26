using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationTests
{
    [Fact]
    public async Task ValidConfirmation_ActivatesAccountAndCreatesWorkspace()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var before = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        try
        {
            var result = await test.CreateConfirmation()
                .ConfirmAsync(request);

            Assert.Equal(
                AccountRegistrationConfirmationStatus.Success,
                result);

            var user = await test.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Id == before.Id);

            Assert.True(user.EmailConfirmed);
            Assert.True(user.IsActive);
            Assert.True(user.LockoutEnabled);

            Assert.Equal(before.Email, user.Email);
            Assert.Equal(before.PasswordHash, user.PasswordHash);
            Assert.NotEqual(before.SecurityStamp, user.SecurityStamp);

            Assert.Null(user.LastLoginAt);

            Assert.True(await test.Users.CheckPasswordAsync(
                user, request.Password));

            var registration = await test.Db
                .PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == request.RequestId);

            Assert.NotNull(registration.ConsumedAt);
            Assert.Null(registration.CancelledAt);

            var membership = await test.Db.WorkspaceMemberships
                .AsNoTracking()
                .Include(item => item.Workspace)
                .SingleAsync(item => item.UserId == user.Id);

            Assert.Equal(WorkspaceRole.Owner, membership.Role);

            Assert.Equal(
                registration.WorkspaceName,
                membership.Workspace.Name);

            Assert.Equal(1, await test.Db.WorkspaceMemberships
                .CountAsync(item =>
                    item.WorkspaceId == membership.WorkspaceId));

            var delivery = await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == registration.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Cancelled,
                delivery.Status);

            Assert.Null(delivery.ProtectedToken);
            Assert.Null(delivery.LeaseId);
            Assert.NotNull(delivery.CancelledAt);

            Assert.Equal(
                AccountRegistrationConfirmationStatus.InvalidVerification,
                await test.CreateConfirmation()
                    .ConfirmAsync(request));

            Assert.Equal(1, await test.Db.WorkspaceMemberships
                .CountAsync(item => item.UserId == user.Id));

            Assert.Null(test.Db.Database.CurrentTransaction);
            Assert.Empty(test.Db.ChangeTracker.Entries());
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            var workspaceIds = await test.Db.WorkspaceMemberships
                .Where(item => item.UserId == before.Id)
                .Select(item => item.WorkspaceId)
                .ToListAsync();

            await test.Db.WorkspaceMemberships
                .Where(item => item.UserId == before.Id)
                .ExecuteDeleteAsync();

            await test.Db.Workspaces
                .Where(item => workspaceIds.Contains(item.Id))
                .ExecuteDeleteAsync();
        }
    }
}

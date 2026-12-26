using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationSignInTests
{
    [Fact]
    public async Task VerifiedAccount_CanAuthenticateWithOriginalPassword()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var userId = await test.Db.Users
            .Where(item => item.Email == test.Email)
            .Select(item => item.Id)
            .SingleAsync();

        try
        {
            Assert.Equal(
                AccountRegistrationConfirmationStatus.Success,
                await test.CreateConfirmation()
                    .ConfirmAsync(request));

            using var scope = test.CreateIndependentScope();

            var users = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var signIn = scope.ServiceProvider
                .GetRequiredService<SignInManager<ApplicationUser>>();

            var user = await users.FindByIdAsync(userId);

            Assert.NotNull(user);
            Assert.True(user.EmailConfirmed);

            var accepted =
                await signIn.CheckPasswordSignInAsync(
                    user,
                    request.Password,
                    lockoutOnFailure: true);

            Assert.True(accepted.Succeeded);

            var rejected =
                await signIn.CheckPasswordSignInAsync(
                    user,
                    "Wrong-synthetic-password-456!",
                    lockoutOnFailure: true);

            Assert.False(rejected.Succeeded);

            var membership =
                await test.Db.WorkspaceMemberships
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.UserId == userId);

            Assert.Equal(WorkspaceRole.Owner, membership.Role);
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            var workspaceIds =
                await test.Db.WorkspaceMemberships
                    .Where(item => item.UserId == userId)
                    .Select(item => item.WorkspaceId)
                    .ToListAsync();

            await test.Db.WorkspaceMemberships
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            await test.Db.Workspaces
                .Where(item => workspaceIds.Contains(item.Id))
                .ExecuteDeleteAsync();
        }
    }
}

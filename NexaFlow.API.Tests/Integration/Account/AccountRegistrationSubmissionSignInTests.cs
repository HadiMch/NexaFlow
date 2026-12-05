using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionSignInTests
{
    [Fact]
    public async Task CorrectPassword_CannotSignInBeforeVerification()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await test.CreateService().SubmitAsync(request));

        using var scope = test.CreateIndependentScope();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var signIn = scope.ServiceProvider
            .GetRequiredService<SignInManager<ApplicationUser>>();

        var user = await users.FindByEmailAsync(request.Email);

        Assert.NotNull(user);
        Assert.False(user.EmailConfirmed);

        Assert.True(await users.CheckPasswordAsync(
            user, request.Password));

        var result = await signIn.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        Assert.False(result.Succeeded);
        Assert.True(result.IsNotAllowed);

        var stored = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.False(stored.EmailConfirmed);
        Assert.Null(stored.LastLoginAt);
        Assert.Equal(0, stored.AccessFailedCount);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));
    }
}

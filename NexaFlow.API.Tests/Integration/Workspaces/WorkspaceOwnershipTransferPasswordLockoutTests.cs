using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferPasswordLockoutTests
{
    [Fact]
    public async Task LockedAccount_CannotConfirmPassword()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("locked-transfer");

        var update = await fixture.Users.SetLockoutEndDateAsync(
            user, DateTimeOffset.UtcNow.AddMinutes(15));

        Assert.True(update.Succeeded);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferPasswordService>();

        var result = await service.VerifyAsync(
            user.Id, AuthenticationTestFixture.Password);

        Assert.Equal(
            WorkspaceOwnershipTransferPasswordStatus.AccountLocked,
            result.Status);

        Assert.Null(result.SecurityStamp);
    }

    [Fact]
    public async Task IncorrectPassword_IncrementsFailedAttempts()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("failed-transfer");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferPasswordService>();

        var result = await service.VerifyAsync(
            user.Id, "IncorrectPassword!123");

        Assert.Equal(
            WorkspaceOwnershipTransferPasswordStatus.VerificationFailed,
            result.Status);

        var stored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(1, stored.AccessFailedCount);
    }
}

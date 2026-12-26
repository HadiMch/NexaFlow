using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferPasswordRotationTests
{
    [Fact]
    public async Task PasswordChange_InvalidatesPreviousConfirmation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        using var scope = fixture.CreateIndependentScope();

        var passwords = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferPasswordService>();

        var confirmation = await passwords.VerifyAsync(
            owner.Id, AuthenticationTestFixture.Password);

        Assert.Equal(
            WorkspaceOwnershipTransferPasswordStatus.Verified,
            confirmation.Status);

        var current = await fixture.Users.FindByIdAsync(owner.Id);

        Assert.NotNull(current);

        const string newPassword = "ChangedTransferPassword!2026";

        var changed = await fixture.Users.ChangePasswordAsync(
            current,
            AuthenticationTestFixture.Password,
            newPassword);

        Assert.True(changed.Succeeded);

        Assert.NotEqual(
            confirmation.SecurityStamp,
            current.SecurityStamp);

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateService(fixture.Db)
            .IssueAsync(
                workspace.Id,
                owner.Id,
                recipient.Id,
                expectedSecurityStamp: confirmation.SecurityStamp,
                requirePasswordConfirmation: true);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            result.Status);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        var renewed = await passwords.VerifyAsync(
            owner.Id, newPassword);

        Assert.Equal(
            WorkspaceOwnershipTransferPasswordStatus.Verified,
            renewed.Status);

        Assert.NotEqual(
            confirmation.SecurityStamp,
            renewed.SecurityStamp);
    }
}

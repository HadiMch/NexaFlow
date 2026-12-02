using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferProtectedIssuanceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Issuance_RequiresCorrectPassword(bool correct)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, owner.Id);

        Assert.NotEqual(Guid.Empty, sessionId);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferProtectedIssuanceService>();

        var result = await service.IssueAsync(
            workspace.Id,
            owner.Id,
            recipient.Id,
            correct
                ? AuthenticationTestFixture.Password
                : "IncorrectPassword!123",
            sessionId);

        Assert.Equal(
            correct
                ? WorkspaceOwnershipTransferPasswordStatus.Verified
                : WorkspaceOwnershipTransferPasswordStatus.VerificationFailed,
            result.PasswordStatus);

        if (correct)
        {
            Assert.NotNull(result.Issuance);

            Assert.Equal(
                WorkspaceOwnershipTransferIssuanceStatus.Created,
                result.Issuance.Status);
        }
        else
        {
            Assert.Null(result.Issuance);
        }

        Assert.Equal(
            correct ? 1 : 0,
            await fixture.Db.WorkspaceOwnershipTransfers
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id));
    }
}

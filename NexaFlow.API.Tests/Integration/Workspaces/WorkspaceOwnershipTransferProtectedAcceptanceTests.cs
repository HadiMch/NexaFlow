using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferProtectedAcceptanceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Acceptance_RequiresCorrectPassword(bool correct)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, recipient.Id);

        Assert.NotEqual(Guid.Empty, sessionId);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferProtectedResponseService>();

        var result = await service.AcceptAsync(
            issuance.TransferId!.Value,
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
            Assert.Equal(
                WorkspaceOwnershipTransferResponseResult.Accepted,
                result.Response);
        }
        else
        {
            Assert.Null(result.Response);
        }

        var currentOwner = await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.Role == WorkspaceRole.Owner)
            .Select(member => member.UserId)
            .SingleAsync();

        Assert.Equal(
            correct ? recipient.Id : owner.Id,
            currentOwner);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Equal(correct, stored.AcceptedAt.HasValue);
    }
}

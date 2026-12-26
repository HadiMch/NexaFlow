using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseSessionTests
{
    [Theory]
    [InlineData("revoked", true)]
    [InlineData("expired", true)]
    [InlineData("wrong-account", true)]
    [InlineData("missing", true)]
    [InlineData("empty", true)]
    [InlineData("revoked", false)]
    [InlineData("expired", false)]
    [InlineData("wrong-account", false)]
    [InlineData("missing", false)]
    [InlineData("empty", false)]
    public async Task InvalidSession_PreventsResponse(
        string scenario,
        bool accept)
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
            await WorkspaceOwnershipTransferInvalidSessionTestHelper
                .CreateAsync(
                    fixture.Db, recipient.Id, owner.Id, scenario);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferProtectedResponseService>();

        var id = issuance.TransferId!.Value;

        if (accept)
        {
            var result = await service.AcceptAsync(
                id, recipient.Id,
                AuthenticationTestFixture.Password, sessionId);

            Assert.Equal(
                WorkspaceOwnershipTransferPasswordStatus.Verified,
                result.PasswordStatus);

            Assert.Equal(
                WorkspaceOwnershipTransferResponseResult.Unavailable,
                result.Response);
        }
        else
        {
            Assert.Equal(
                WorkspaceOwnershipTransferResponseResult.Unavailable,
                await service.DeclineAsync(
                    id, recipient.Id, sessionId));
        }

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationSessionTests
{
    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("wrong-account")]
    [InlineData("missing")]
    [InlineData("empty")]
    public async Task InvalidSession_PreventsCancellation(
        string scenario)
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
                    fixture.Db, owner.Id, recipient.Id, scenario);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferCancellationService>();

        var id = issuance.TransferId!.Value;

        var result = await service.CancelAsync(
            workspace.Id, id, owner.Id, sessionId);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Forbidden,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
    }
}

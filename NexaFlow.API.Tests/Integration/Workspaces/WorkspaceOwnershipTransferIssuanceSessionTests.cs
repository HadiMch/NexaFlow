using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceSessionTests
{
    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("wrong-account")]
    [InlineData("missing")]
    [InlineData("empty")]
    public async Task InvalidSession_PreventsIssuance(string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var sessionId =
            await WorkspaceOwnershipTransferInvalidSessionTestHelper
                .CreateAsync(
                    fixture.Db, owner.Id, recipient.Id, scenario);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferProtectedIssuanceService>();

        var result = await service.IssueAsync(
            workspace.Id,
            owner.Id,
            recipient.Id,
            AuthenticationTestFixture.Password,
            sessionId);

        Assert.Equal(
            WorkspaceOwnershipTransferPasswordStatus.Verified,
            result.PasswordStatus);

        Assert.NotNull(result.Issuance);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            result.Issuance.Status);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}

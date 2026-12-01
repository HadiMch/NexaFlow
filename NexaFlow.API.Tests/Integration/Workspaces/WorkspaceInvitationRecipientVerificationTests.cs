using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationRecipientVerificationTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("wrong-email", false)]
    [InlineData("wrong-user", false)]
    [InlineData("inactive", false)]
    [InlineData("unconfirmed", false)]
    [InlineData("empty-user", false)]
    [InlineData("empty-email", false)]
    [InlineData("null-user", false)]
    [InlineData("null-email", false)]
    public async Task Verification_RequiresEligibleRecipient(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "invitation-recipient",
            emailConfirmed: scenario != "unconfirmed",
            isActive: scenario != "inactive");

        string? userId = user.Id;
        string? email = user.NormalizedEmail;

        switch (scenario)
        {
            case "wrong-email":
                email = "OTHER@EXAMPLE.COM";
                break;

            case "wrong-user":
                userId = Guid.NewGuid().ToString();
                break;

            case "empty-user":
                userId = string.Empty;
                break;

            case "empty-email":
                email = string.Empty;
                break;

            case "null-user":
                userId = null;
                break;

            case "null-email":
                email = null;
                break;
        }

        var service =
            new WorkspaceInvitationRecipientVerificationService(
                fixture.Db);

        Assert.Equal(
            expected,
            await service.IsEligibleAsync(userId, email));
    }
}

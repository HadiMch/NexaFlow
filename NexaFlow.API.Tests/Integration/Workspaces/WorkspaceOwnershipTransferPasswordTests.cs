using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferPasswordTests
{
    [Theory]
    [InlineData("correct")]
    [InlineData("incorrect")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("missing-user")]
    [InlineData("empty")]
    [InlineData("oversized")]
    public async Task PasswordVerification_EnforcesAccountSecurity(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "transfer-password",
            emailConfirmed: scenario != "unconfirmed",
            isActive: scenario != "inactive");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider.GetRequiredService<
            WorkspaceOwnershipTransferPasswordService>();

        var userId = scenario == "missing-user"
            ? Guid.NewGuid().ToString()
            : user.Id;

        var password = scenario switch
        {
            "incorrect" => "IncorrectPassword!123",
            "empty" => "",
            "oversized" => new string('a', 257),
            _ => AuthenticationTestFixture.Password
        };

        var result = await service.VerifyAsync(userId, password);

        var expected = scenario switch
        {
            "correct" =>
                WorkspaceOwnershipTransferPasswordStatus.Verified,
            "empty" or "oversized" =>
                WorkspaceOwnershipTransferPasswordStatus.InvalidRequest,
            _ =>
                WorkspaceOwnershipTransferPasswordStatus.VerificationFailed
        };

        Assert.Equal(expected, result.Status);

        if (scenario == "correct")
        {
            Assert.False(string.IsNullOrWhiteSpace(
                result.SecurityStamp));
        }
        else
        {
            Assert.Null(result.SecurityStamp);
        }
    }
}

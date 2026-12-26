using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaHttpSecurityTests
{
    [Fact]
    public async Task LoginCompletion_RejectsMissingCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/auth/mfa/complete",
            new
            {
                ChallengeToken = new string('A', 43),
                Code = "123456",
                UseRecoveryCode = false
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        AccountMfaHttpTestHelper.AssertNoAuthenticationCookie(response);
    }

    [Theory]
    [InlineData("enroll")]
    [InlineData("confirm")]
    [InlineData("disable")]
    [InlineData("recovery-codes/regenerate")]
    public async Task Management_RequiresAuthentication(
        string endpoint)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            $"/api/account/mfa/{endpoint}",
            csrf,
            new
            {
                Password = AuthenticationTestFixture.Password,
                Code = "123456",
                UseRecoveryCode = false
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Status_RequiresAuthentication()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/account/mfa/status");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}

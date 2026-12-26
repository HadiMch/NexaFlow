using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

internal static class AccountMfaTestHelper
{
    internal static async Task<AccountSession> CreateSessionAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user)
    {
        using var scope = fixture.CreateIndependentScope();

        return await scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>()
            .CreateAsync(
                user.Id,
                "NexaFlow MFA Integration Test");
    }

    internal static async Task<AccountMfaEnrollmentResult> BeginAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user,
        Guid sessionId)
    {
        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountMfaEnrollmentService>()
            .BeginAsync(
                user.Id,
                sessionId,
                user.SecurityStamp!,
                AuthenticationTestFixture.Password,
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);

        return Assert.IsType<AccountMfaEnrollmentResult>(
            result.Value);
    }

    internal static string GenerateTotp(string key)
    {
        Assert.True(AccountMfaBase32.TryDecode(
            key, out var secret));

        try
        {
            return AccountMfaTotpService.GenerateCode(
                secret,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        }
        finally
        {
            System.Security.Cryptography
                .CryptographicOperations.ZeroMemory(secret);
        }
    }

    internal static async Task<AccountMfaConfirmationResult>
        EnableAsync(
            AuthenticationTestFixture fixture,
            ApplicationUser user,
            AccountSession session)
    {
        var enrollment = await BeginAsync(
            fixture,
            user,
            session.Id);

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<
                AccountMfaEnrollmentConfirmationService>()
            .ConfirmAsync(
                user.Id,
                session.Id,
                user.SecurityStamp!,
                GenerateTotp(enrollment.Key),
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);

        return Assert.IsType<AccountMfaConfirmationResult>(
            result.Value);
    }

    internal static async Task<AccountMfaChallengeResult>
        IssueChallengeAsync(
            AuthenticationTestFixture fixture,
            string userId)
    {
        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<
                AccountMfaChallengeIssuanceService>()
            .IssueAsync(
                userId,
                AuthenticationTestFixture.Password,
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            result.Status);

        return Assert.IsType<AccountMfaChallengeResult>(
            result.Value);
    }

    internal static async Task<
        AccountMfaOperationResult<AccountMfaVerifiedSession>>
        CompleteAsync(
            AuthenticationTestFixture fixture,
            string challenge,
            string code,
            bool recovery = true)
    {
        using var scope = fixture.CreateIndependentScope();

        return await scope.ServiceProvider
            .GetRequiredService<
                AccountMfaLoginCompletionService>()
            .CompleteAsync(
                challenge,
                code,
                recovery,
                "NexaFlow MFA Integration Test",
                CancellationToken.None);
    }
}

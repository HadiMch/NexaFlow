using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordResetTransactionTestHelper
{
    internal const string NewPassword =
        "NexaFlowRecoveredPassword!2026";

    internal static async Task<(
        PendingPasswordReset Request,
        string EncodedToken)> CreatePersistedRequestAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user)
    {
        var result =
            await PasswordResetConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(result.Request);

        await fixture.Db.SaveChangesAsync();

        return result;
    }

    internal static ConfirmPasswordResetDto CreateDto(
        Guid requestId,
        string token,
        string password = NewPassword)
    {
        return new ConfirmPasswordResetDto
        {
            RequestId = requestId.ToString("D"),
            Token = token,
            NewPassword = password,
            ConfirmNewPassword = password
        };
    }

    internal static async Task<PasswordResetConfirmationResult>
        ConfirmAsync(
            AuthenticationTestFixture fixture,
            ConfirmPasswordResetDto request,
            CancellationToken cancellationToken = default)
    {
        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<PasswordResetConfirmationService>();

        return await service.ConfirmAsync(
            request,
            cancellationToken);
    }
}

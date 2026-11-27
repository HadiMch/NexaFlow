using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordResetConfirmationTestHelper
{
    internal static async Task<(
        PendingPasswordReset Request,
        string EncodedToken)> CreateRequestAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user)
    {
        using var scope = fixture.CreateIndependentScope();

        var factory = scope.ServiceProvider
            .GetRequiredService<PendingPasswordResetFactory>();

        var token = await fixture.Users
            .GeneratePasswordResetTokenAsync(user);

        var request = factory.Create(user, token);

        var encodedToken = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));

        return (request, encodedToken);
    }

    internal static PasswordResetConfirmationValidator CreateValidator(
        AuthenticationTestFixture fixture)
    {
        return new PasswordResetConfirmationValidator(
            fixture.Users,
            new AccountVerificationTokenService(),
            TimeProvider.System);
    }
}

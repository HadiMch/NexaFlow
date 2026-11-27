using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordResetConfirmationHttpTestHelper
{
    internal const string Endpoint =
        "/api/account/password-reset/confirm";

    internal static async Task<HttpResponseMessage> ConfirmHttpAsync(
        AuthenticationTestFixture fixture,
        Guid requestId,
        string token,
        string password =
            PasswordResetTransactionTestHelper.NewPassword)
    {
        var csrf = await fixture.GetCsrfAsync();

        return await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            PasswordResetTransactionTestHelper.CreateDto(
                requestId,
                token,
                password));
    }
}

using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountPasswordTransactionTestHelper
{
    internal const string NewPassword =
        "NexaFlowChangedSecurePassword!2026";

    internal static AccountPasswordService CreateService(
        AuthenticationTestFixture fixture)
    {
        return new AccountPasswordService(
            fixture.Db,
            fixture.Users,
            new AccountVerificationInvalidationService(
                fixture.Db,
                TimeProvider.System),
            new AccountSecurityNotificationOutboxWriter(
                fixture.Db,
                TimeProvider.System));
    }

    internal static ChangePasswordDto CreateRequest(
        string currentPassword = AuthenticationTestFixture.Password,
        string newPassword = NewPassword)
    {
        return new ChangePasswordDto
        {
            CurrentPassword = currentPassword,
            NewPassword = newPassword,
            ConfirmNewPassword = newPassword
        };
    }
}

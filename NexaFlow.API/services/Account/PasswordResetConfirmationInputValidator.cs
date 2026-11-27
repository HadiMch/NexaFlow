using NexaFlow.API.DTOs.Account;

namespace NexaFlow.API.Services.Account;

internal static class PasswordResetConfirmationInputValidator
{
    internal static bool TryGetRequestId(
        ConfirmPasswordResetDto request,
        out Guid requestId)
    {
        requestId = Guid.Empty;

        return !string.IsNullOrWhiteSpace(request.RequestId) &&
            request.RequestId.Length <= 128 &&
            Guid.TryParseExact(
                request.RequestId,
                "D",
                out requestId) &&
            requestId != Guid.Empty;
    }

    internal static bool HasValidPassword(
        ConfirmPasswordResetDto request)
    {
        return !string.IsNullOrWhiteSpace(request.NewPassword) &&
            request.NewPassword.Length >= 14 &&
            request.NewPassword.Length <= 256 &&
            string.Equals(
                request.NewPassword,
                request.ConfirmNewPassword,
                StringComparison.Ordinal);
    }
}

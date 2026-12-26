using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Controllers;

internal static class AccountMfaHttpResult
{
    public static IActionResult Failure(
        AccountMfaOperationStatus status,
        HttpResponse? response = null,
        int? retryAfterSeconds = null)
    {
        if (status == AccountMfaOperationStatus.LockedOut)
        {
            var seconds = retryAfterSeconds is > 0
                ? retryAfterSeconds.Value
                : 900;

            if (response is not null)
            {
                response.Headers.RetryAfter =
                    seconds.ToString(
                        System.Globalization.CultureInfo.InvariantCulture);
            }

            return new ObjectResult(new
            {
                code = "account_locked",
                message = "Too many unsuccessful attempts. Your account is temporarily locked.",
                retryAfterSeconds = seconds
            })
            {
                StatusCode = StatusCodes.Status429TooManyRequests
            };
        }

        return status switch
        {
            AccountMfaOperationStatus.Disabled =>
                new NotFoundResult(),

            AccountMfaOperationStatus.InvalidAccount or
            AccountMfaOperationStatus.InvalidSession =>
                new UnauthorizedResult(),

            AccountMfaOperationStatus.AlreadyEnabled or
            AccountMfaOperationStatus.NotEnabled or
            AccountMfaOperationStatus.EnrollmentUnavailable or
            AccountMfaOperationStatus.VerificationUnavailable =>
                new ConflictObjectResult(new
                {
                    code = "mfa_state_conflict",
                    message = "The MFA operation is unavailable."
                }),

            AccountMfaOperationStatus.InvalidPassword or
            AccountMfaOperationStatus.InvalidCode =>
                new BadRequestObjectResult(new
                {
                    code = "invalid_mfa_verification",
                    message = "Unable to verify the supplied credentials."
                }),

            _ => new StatusCodeResult(
                StatusCodes.Status500InternalServerError)
        };
    }
}

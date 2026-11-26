using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/account/password-reset")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountPasswordResetController(
    IAntiforgery antiforgery,
    PasswordResetSubmissionService submissions)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("request")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.PasswordResetRequestPolicy)]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] RequestPasswordResetDto request,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest(new
            {
                message = "Invalid or missing CSRF token."
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Email) ||
            request.Email.Length > 254 ||
            request.Email.Any(char.IsControl) ||
            !EmailAddressValidator.IsValid(request.Email.Trim()))
        {
            return BadRequest(new
            {
                message = "A valid email address is required."
            });
        }

        if (!submissions.TrySubmit(request.Email))
        {
            Response.Headers.RetryAfter = "120";

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Password recovery is temporarily unavailable. Please try again later."
                });
        }

        return Accepted(new
        {
            message = "If an eligible account exists, password reset instructions will be sent."
        });
    }
}

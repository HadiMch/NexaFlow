using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth/register")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountRegistrationConfirmationController(
    IAntiforgery antiforgery,
    AccountRegistrationAvailability availability)
    : ControllerBase
{
    [HttpPost("confirm")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.RegistrationConfirmationPolicy)]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Confirm(
        [FromBody] ConfirmRegistrationRequestDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest(new
            {
                message = "Invalid or missing CSRF token."
            });
        }

        if (!availability.IsAvailable)
        {
            return Unavailable();
        }

        ct.ThrowIfCancellationRequested();

        var service = HttpContext.RequestServices
            .GetRequiredService<
                AccountRegistrationConfirmationService>();

        var result = await service.ConfirmAsync(request, ct);

        return result switch
        {
            AccountRegistrationConfirmationStatus.Success =>
                Ok(new
                {
                    message = "Account verified successfully.",
                    requiresSignIn = true
                }),

            AccountRegistrationConfirmationStatus.InvalidVerification =>
                BadRequest(new
                {
                    message = "The verification or password is invalid or expired."
                }),

            AccountRegistrationConfirmationStatus.ConcurrentModification =>
                Conflict(new
                {
                    message = "Unable to complete verification. Please try again."
                }),

            AccountRegistrationConfirmationStatus.Unavailable =>
                Unavailable(),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "Unable to complete account verification."
                })
        };
    }

    private IActionResult Unavailable()
    {
        return StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            new
            {
                message = "Account registration is currently unavailable."
            });
    }
}

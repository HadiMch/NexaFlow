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
public sealed class AccountRegistrationController(
    IAntiforgery antiforgery,
    AccountRegistrationAvailability availability)
    : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.RegistrationSubmissionPolicy)]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request,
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
            .GetRequiredService<AccountRegistrationSubmissionService>();

        var result = await service.SubmitAsync(request, ct);

        return result switch
        {
            AccountRegistrationSubmissionStatus.Accepted =>
                GenericAcceptance(),

            AccountRegistrationSubmissionStatus.InvalidRequest =>
                BadRequest(new
                {
                    message = "Invalid registration details."
                }),

            _ => Unavailable()
        };
    }

    [HttpPost("with-photo")]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.RegistrationSubmissionPolicy)]
    [RequestSizeLimit(6L * 1024 * 1024)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = 6L * 1024 * 1024)]
    public async Task<IActionResult> RegisterWithPhoto(
        [FromForm] RegisterRequestDto request,
        [FromForm(Name = "photo")] IFormFile? photo,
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

        if (!AccountRegistrationValidation.IsValidRequest(request) ||
            photo is null ||
            photo.Length == 0)
        {
            return BadRequest(new
            {
                message = "Invalid registration details."
            });
        }

        ct.ThrowIfCancellationRequested();

        var processor = HttpContext.RequestServices
            .GetRequiredService<AccountProfilePhotoImageProcessor>();

        byte[] image;

        try
        {
            await using var stream = photo.OpenReadStream();

            image = processor.Process(stream, photo.Length);
        }
        catch (InvalidProfilePhotoException)
        {
            return BadRequest(new
            {
                message = "Choose a valid JPEG, PNG or WebP profile photo."
            });
        }

        ct.ThrowIfCancellationRequested();

        var storage = HttpContext.RequestServices
            .GetRequiredService<IAccountProfilePhotoStorage>();

        var service = HttpContext.RequestServices
            .GetRequiredService<AccountRegistrationSubmissionService>();

        var result = await service.SubmitAsync(
            request, ct, image, storage);

        return result switch
        {
            AccountRegistrationSubmissionStatus.Accepted =>
                GenericAcceptance(),

            AccountRegistrationSubmissionStatus.InvalidRequest =>
                BadRequest(new
                {
                    message = "Invalid registration details."
                }),

            _ => Unavailable()
        };
    }

    [HttpPost("resend")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.RegistrationResendPolicy)]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Resend(
        [FromBody] ResendRegistrationVerificationDto request,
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
            .GetRequiredService<AccountRegistrationResendService>();

        var result = await service.ResendAsync(request, ct);

        return result switch
        {
            AccountRegistrationResendStatus.Accepted =>
                GenericAcceptance(),

            AccountRegistrationResendStatus.InvalidRequest =>
                BadRequest(new
                {
                    message = "Invalid registration details."
                }),

            _ => Unavailable()
        };
    }

    private IActionResult GenericAcceptance()
    {
        return Accepted(new
        {
            message = "If the account is eligible, a verification email will be sent."
        });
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

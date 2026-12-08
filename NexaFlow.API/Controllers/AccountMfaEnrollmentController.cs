using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Mfa;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/mfa")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountMfaEnrollmentController(
    IOptions<AccountMfaOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    IAntiforgery antiforgery,
    AccountMfaStatusService statusService)
    : ControllerBase
{
    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var context = await ReadContextAsync();

        if (context is null)
            return Unauthorized();

        var status = await statusService.GetAsync(
            context.UserId,
            context.SessionId,
            ct);

        if (status is null)
            return Unauthorized();

        return Ok(status);
    }

    [HttpPost("enroll")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> Enroll(
        [FromBody] AccountMfaEnrollmentRequest request,
        CancellationToken ct)
    {
        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await ReadContextAsync();

        if (context is null)
            return Unauthorized();

        var service = HttpContext.RequestServices
            .GetRequiredService<AccountMfaEnrollmentService>();

        var result = await service.BeginAsync(
            context.UserId,
            context.SessionId,
            context.SecurityStamp,
            request.Password,
            ct);

        if (result.Value is null)
            return AccountMfaHttpResult.Failure(result.Status, Response, result.RetryAfterSeconds);

        return Ok(result.Value);
    }

    [HttpPost("confirm")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> Confirm(
        [FromBody] AccountMfaConfirmationRequest request,
        CancellationToken ct)
    {
        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await ReadContextAsync();

        if (context is null)
            return Unauthorized();

        var service = HttpContext.RequestServices
            .GetRequiredService<
                AccountMfaEnrollmentConfirmationService>();

        var result = await service.ConfirmAsync(
            context.UserId,
            context.SessionId,
            context.SecurityStamp,
            request.Code,
            ct);

        if (result.Value is null)
            return AccountMfaHttpResult.Failure(result.Status, Response, result.RetryAfterSeconds);

        await signInManager.SignOutAsync();

        return Ok(result.Value);
    }

    private Task<AccountMfaRequestContext?> ReadContextAsync() =>
        AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);
}

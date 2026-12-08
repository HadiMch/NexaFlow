using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Passkeys;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/passkeys")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountPasskeyEnrollmentController(
    IOptions<AccountPasskeyOptions> options,
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    IAntiforgery antiforgery)
    : ControllerBase
{
    [HttpPost("enrollment/options")]
    [EnableRateLimiting(AccountRateLimitingExtensions.MfaManagementPolicy)]
    public async Task<IActionResult> BeginEnrollment(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!options.Value.Enabled)
            return NotFound();

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        var account = await users.FindByIdAsync(context.UserId);

        if (account is null)
            return Unauthorized();

        var service = HttpContext.RequestServices
            .GetRequiredService<AccountPasskeyEnrollmentService>();

        var result = await service.BeginAsync(
            account,
            context.SessionId,
            context.SecurityStamp,
            ct);

        if (result is null)
            return Conflict(new
            {
                code = "passkey_enrollment_unavailable",
                message = "Passkey enrollment is unavailable."
            });

        return Ok(new AccountPasskeyEnrollmentOptionsResponse(
            result.Value.CeremonyId,
            result.Value.PublicKey));
    }
}
